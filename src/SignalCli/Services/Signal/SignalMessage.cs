using Microsoft.Extensions.Logging;
using SignalCli.Interfaces.FileSystem;
using SignalCli.Interfaces.Signal;
using SignalCli.Interfaces.SignalCli;
using SignalCli.Logging;
using SignalCli.Models.Signal.Message;
using SignalCli.Serialization;
using SignalCli.Services.FileSystem;
using SignalCli.Utilities;

namespace SignalCli.Services.Signal
{
    // A.13: IDisposable прибрано — клас не тримає жодних ресурсів (тимчасові файли вкладень
    // диспозяться у finally внутрі SendUnifiedMessageAsync).
    internal sealed class SignalMessage(ISignalCliClient signalCliClient, ILogger<SignalMessage> logger)
        : ISignalMessage
    {
        private readonly ISignalCliClient _signalCliClient =
            signalCliClient ?? throw new ArgumentNullException(nameof(signalCliClient));

        private readonly ILogger<SignalMessage> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // signal-cli приймає вкладення двома способами:
        //   1) data-URI з base64 — вбудовується прямо в JSON-RPC запит (не потребує
        //      спільної файлової системи);
        //   2) шлях до файлу — демон читає файл із диска (JSON лишається малим).
        //
        // signal-cli-protocol-alignment §5 (attachment-threshold-margin): signal-cli парсить
        // вхідний JSON через Jackson 2.20.2 (`gradle/libs.versions.toml:10` @ bda4e7f), у якого
        // StreamReadConstraints.maxStringLength = 20_000_000 символів ПЕР STRING TOKEN.
        // base64-кодування інфлейтить байти на 4/3 (X raw → (X*4/3) chars), тож:
        //   12M raw × 4/3 = 16M encoded — 4M margin'у на решту `send` JSON envelope
        //   (recipient, message body, mentions[], quote*, sticker, etc.) під Jackson cap'ом.
        // Попереднє значення 15M давало 20M encoded — точно на cap'і з нульовим запасом,
        // що інколи призводило до StreamConstraintsException при вкладеннях близьких до межі.
        // Більші вкладення йдуть через temp-файл; клієнт додатково перевіряє довжину всього
        // рядка запиту проти 20M (per-line check, окремий від Jackson per-token).
        private const long MaxInlineEncodedAttachmentBytes = 12_000_000;

        // post-modernize-tuning §8c.6 (audit C7): уніфікований DTO замість 23 окремих
        // параметрів. Public-обгортки нижче (SendTextMessageAsync/SendAttachmentAsync/
        // SendStickerAsync) будують UnifiedSendRequest з типобезпечного *MessageOptions.
        //
        // CA2208 suppressed: цей internal-метод пере-throw'ує ArgumentException у caller-context;
        // paramName має лишатися consumer-visible (`recipients`/`quoteTimestamp`), а не `req`.
        // Analyzer перевіряє локальний scope методу, що тут helpful-friendly false-positive.
#pragma warning disable CA2208
        private async Task<SendMessageResponse> SendUnifiedMessageAsync(
            UnifiedSendRequest req,
            CancellationToken cancellationToken = default)
        {
            // post-modernize-tuning §8c.5 (audit C9): single-pass materialization —
            // якщо викликач передав stateful IEnumerable (зчитує файл, ітерує DB),
            // ми обходимо джерело РІВНО ОДИН раз. Інакше ValidateRecipients + 2× Where
            // = 3 ітерації, що для side-effect'ивних джерел — баг.
            var recipientList = req.Recipients as IReadOnlyList<IRecipient> ?? req.Recipients.ToList();
            ValidateRecipients(recipientList);

            // A.10: switch по enum-у замість порівняння рядків.
            string message = req.Message;
            var textStyles = req.ExternalTextStyles;
            if (req.TextMode == TextStyleMode.Styled)
            {
                var parser = new TextStyleParser(message);
                (message, var parsedTextStyles) = parser.Parse();
                textStyles = parsedTextStyles.Count > 0 ? parsedTextStyles : null;
            }

            // §8c.5: single-pass split на users vs groups; уникаємо двох окремих Where-проходів.
            List<string> userRecipients = [];
            List<string> groupRecipients = [];
            foreach (var r in recipientList)
            {
                (r.IsGroup ? groupRecipients : userRecipients).Add(r.Identifier);
            }
            if (groupRecipients.Count > 1)
            {
                throw new ArgumentException("Для групових повідомлень допускається лише один отримувач",
                    paramName: "recipients");
            }

            // F8: змішування «1 група + N користувачів» раніше проходило цю перевірку
            // (Count>1 && Count>1 — недосяжно для першого > 1), і signal-cli отримував
            // некоректний send. Тепер відкидаємо БУДЬ-ЯКЕ змішування user+group в одному виклику.
            if (groupRecipients.Count > 0 && userRecipients.Count > 0)
            {
                throw new ArgumentException(
                    "Не можна змішувати отримувачів-користувачів і отримувачів-груп у одному повідомленні",
                    paramName: "recipients");
            }

            if ((req.QuoteTimestamp != null || req.QuoteAuthor != null || req.QuoteMessage != null) &&
                (req.QuoteTimestamp == null || req.QuoteAuthor == null || req.QuoteMessage == null))
            {
                // F24: ArgumentException.ParamName має бути одне ім'я параметра — не joined-list.
                // Перелік невказаних полів кладемо в текст повідомлення.
                throw new ArgumentException(
                    "Для цитування повідомлення необхідно вказати всі три параметри: " +
                    $"{nameof(req.QuoteTimestamp)}, {nameof(req.QuoteAuthor)} та {nameof(req.QuoteMessage)}",
                    paramName: "quoteTimestamp"
                );
            }

            // Обробка вкладень: конвертуємо кожне вкладення в рядок Data URI
            List<string> processedAttachments = [];
            var attachmentEntries = req.Attachments as IAttachmentEntry[] ??
                                    (req.Attachments ?? Array.Empty<IAttachmentEntry>()).ToArray();

            // Сумарний розмір після base64 (4/3 від сирого). Порівнюємо із порогом, нижчим
            // за ліміт Jackson (див. MaxInlineEncodedAttachmentBytes), щоб вирішити спосіб передачі.
            var rawSize = attachmentEntries.Sum(x => (long)x.Data.Length);
            var encodedSize = (rawSize / 3) * 4;
            if (encodedSize < MaxInlineEncodedAttachmentBytes)
            {
                // Малий обсяг -> інлайн data-URI (JSON лишається в межах ліміту Jackson).
                foreach (var attach in attachmentEntries)
                {
                    if (attach is AttachmentEntry entry)
                    {
                        processedAttachments.Add(entry.ToDataUri());
                    }
                    else
                    {
                        throw new InvalidOperationException("Непідтримуваний тип вкладення.");
                    }
                }
            }
            else
            {
                // Великий обсяг -> temp-файли + шляхи, щоб JSON-рядок не перевищив ліміт Jackson.
                foreach (var attach in attachmentEntries)
                {
                    if (attach is AttachmentEntry entry)
                    {
                        entry.SaveToTempFile();
                        if (string.IsNullOrEmpty(entry.FilePath))
                            throw new InvalidOperationException("Помилка при збереженні вкладення.");
                        processedAttachments.Add(entry.FilePath);
                    }
                    else
                    {
                        throw new InvalidOperationException("Непідтримуваний тип вкладення.");
                    }
                }
            }

            // Формуємо DTO для відправки, включаючи параметри цитування (QuoteTextStyle та QuoteAttachment)
            var parameters = new SendMessageFullParameters(
                Account: req.Account,
                Recipients: userRecipients,
                GroupIds: groupRecipients.Count == 0 ? null : groupRecipients,
                NoteToSelf: req.NoteToSelf,
                EndSession: req.EndSession,
                Message: message,
                Attachments: processedAttachments.Count == 0 ? null : processedAttachments,
                Mentions: req.Mentions ?? null,
                TextStyle: textStyles,
                QuoteTimestamp: req.QuoteTimestamp,
                QuoteAuthor: req.QuoteAuthor,
                QuoteMessage: req.QuoteMessage,
                QuoteMention: req.QuoteMentions ?? null,
                QuoteTextStyle: req.QuoteTextStyles ?? null,
                QuoteAttachment: req.QuoteAttachments ?? null,
                PreviewUrl: req.PreviewUrl,
                PreviewTitle: req.PreviewTitle,
                PreviewDescription: req.PreviewDescription,
                PreviewImage: req.PreviewImage,
                Sticker: req.Sticker,
                StoryTimestamp: req.StoryTimestamp,
                StoryAuthor: req.StoryAuthor,
                EditTimestamp: req.EditTimestamp
            );

            try
            {
                var response = await _signalCliClient
                    .InvokeMethodAsync(
                        "send",
                        parameters,
                        SignalJsonContext.Default.SendMessageFullParameters,
                        SignalJsonContext.Default.SendMessageResponse,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (response == null)
                {
                    SignalMessageLog.SendNullResponse(_logger);
                    throw new InvalidOperationException("Null response from server");
                }

                SignalMessageLog.SendOk(_logger, response.TimeStamp);
                return response;
            }
            // post-modernize-tuning §8c.7 (audit C8): bare catch-and-rethrow прибрано.
            // ActivitySource у JsonRpcClient (§11.A.2) уже фіксує exception-type-name.
            // finally-блок зберігаємо — він диспозить temp-файли вкладень, які
            // ОБОВ'ЯЗКОВО мають бути прибрані незалежно від результату send'у.
            finally
            {
                foreach (var attach in attachmentEntries)
                {
                    if (attach is AttachmentEntry entry)
                    {
                        entry.DeleteTempFile();
                    }
                }
            }
        }
#pragma warning restore CA2208

        /// <summary>
        /// Обгортка для відправки звичайного текстового повідомлення без вкладень.
        /// Підтримує цитування та прев’ю посилань.
        /// </summary>
        public async Task<SendMessageResponse> SendTextMessageAsync(
            TextMessageOptions options,
            CancellationToken cancellationToken = default)
        {
            // F12: явний guard замість NRE при доступі до options.Account.
            ArgumentNullException.ThrowIfNull(options);
            // post-modernize-tuning §8c.6 (audit C7): UnifiedSendRequest DTO замість 23 params.
            var req = new UnifiedSendRequest(
                Account: options.Account,
                Recipients: options.Recipients,
                Message: options.Message,
                NoteToSelf: false,
                EndSession: false,
                // A.10: enum замість stringly-typed "styled".
                TextMode: options.UseStyle ? TextStyleMode.Styled : TextStyleMode.None,
                Attachments: null,
                Mentions: options.Mentions,
                QuoteTimestamp: null,
                QuoteAuthor: null,
                QuoteMessage: null,
                QuoteMentions: null,
                QuoteTextStyles: null,
                QuoteAttachments: null,
                ExternalTextStyles: options.TextStyles,
                EditTimestamp: null,
                Sticker: null,
                PreviewUrl: options.PreviewUrl,
                PreviewTitle: options.PreviewTitle,
                PreviewDescription: options.PreviewDescription,
                PreviewImage: options.PreviewImage,
                StoryTimestamp: null,
                StoryAuthor: null);
            return await SendUnifiedMessageAsync(req, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Обгортка для відправки повідомлення з вкладенням.
        /// Підтримує цитування. Для групових повідомлень допускається лише один отримувач.
        /// </summary>
        public async Task<SendMessageResponse> SendAttachmentAsync(
            AttachmentMessageOptions options,
            CancellationToken cancellationToken = default)
        {
            // F12: явний guard замість NRE при доступі до options.Account.
            ArgumentNullException.ThrowIfNull(options);
            var req = new UnifiedSendRequest(
                Account: options.Account,
                Recipients: options.Recipients,
                Message: options.Message, // може бути опціональним для attachments
                NoteToSelf: false,
                EndSession: false,
                TextMode: options.UseStyle ? TextStyleMode.Styled : TextStyleMode.None,
                Attachments: options.Attachments,
                Mentions: options.Mentions,
                QuoteTimestamp: null,
                QuoteAuthor: null,
                QuoteMessage: null,
                QuoteMentions: null,
                QuoteTextStyles: null,
                QuoteAttachments: null,
                ExternalTextStyles: null,
                EditTimestamp: null,
                Sticker: null,
                PreviewUrl: null,
                PreviewTitle: null,
                PreviewDescription: null,
                PreviewImage: null,
                StoryTimestamp: null,
                StoryAuthor: null);
            return await SendUnifiedMessageAsync(req, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Обгортка для відправки стікера.
        /// Для групових повідомлень допускається лише один отримувач.
        /// </summary>
        public async Task<SendMessageResponse> SendStickerAsync(
            StickerMessageOptions options,
            CancellationToken cancellationToken = default)
        {
            // F12: явний guard замість NRE при доступі до options.Account.
            ArgumentNullException.ThrowIfNull(options);
            var req = new UnifiedSendRequest(
                Account: options.Account,
                Recipients: options.Recipients,
                Message: string.Empty, // стікер — без тексту
                NoteToSelf: false,
                EndSession: false,
                TextMode: TextStyleMode.None,
                Attachments: null,
                Mentions: options.Mentions,
                QuoteTimestamp: null,
                QuoteAuthor: null,
                QuoteMessage: null,
                QuoteMentions: null,
                QuoteTextStyles: null,
                QuoteAttachments: null,
                ExternalTextStyles: null,
                EditTimestamp: null,
                Sticker: options.Sticker,
                PreviewUrl: null,
                PreviewTitle: null,
                PreviewDescription: null,
                PreviewImage: null,
                StoryTimestamp: null,
                StoryAuthor: null);
            return await SendUnifiedMessageAsync(req, cancellationToken).ConfigureAwait(false);
        }

        // ===== signal-cli-api-coverage Wave 1 (messaging-interactive) =====
        // Кожен з 4-х методів — тонкий wrapper навколо InvokeMethodAsync:
        //   1) ArgumentNullException.ThrowIfNull(options) — fail-fast.
        //   2) Маппінг *Options → *Parameters (consumer-facing → wire-shape).
        //   3) InvokeMethodAsync(method, params, requestInfo, responseInfo, ct) — usual AOT-safe shape.
        //   4) null-response guard + Information-level Ok-лог із timestamp'ом.
        // Виключення (RateLimit/UntrustedIdentity/CaptchaRequired/GroupAdminRequired/JsonRpcException)
        // транспортує JsonRpcClient — тут ми не намагаємось catch + re-wrap.

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendReactionAsync(
            ReactionOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendReactionParameters(
                Account: options.Account,
                Recipients: options.Recipients,
                GroupIds: options.GroupIds,
                Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf,
                NotifySelf: options.NotifySelf,
                Emoji: options.Emoji,
                TargetAuthor: options.TargetAuthor,
                TargetTimestamp: options.TargetTimestamp,
                Remove: options.Remove,
                Story: options.Story);

            var response = await _signalCliClient
                .InvokeMethodAsync(
                    "sendReaction",
                    parameters,
                    SignalJsonContext.Default.SendReactionParameters,
                    SignalJsonContext.Default.SendMessageResponse,
                    cancellationToken)
                .ConfigureAwait(false);

            if (response == null)
            {
                SignalMessageLog.SendNullResponse(_logger);
                throw new InvalidOperationException("Null response from server");
            }

            SignalMessageLog.ReactionOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendReceiptAsync(
            ReceiptOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            // §F7: Recipient — singular, не список. Маппимо як є.
            // ReceiptType (.NET enum) → lowercase wire-string per upstream argparse choices.
            var typeWire = options.Type switch
            {
                ReceiptType.Read => "read",
                ReceiptType.Viewed => "viewed",
                _ => throw new ArgumentOutOfRangeException(nameof(options),
                    $"Невідоме значення ReceiptType: {options.Type}"),
            };
            var parameters = new SendReceiptParameters(
                Account: options.Account,
                Recipient: options.Recipient,
                TargetTimestamps: options.TargetTimestamps,
                Type: typeWire);

            var response = await _signalCliClient
                .InvokeMethodAsync(
                    "sendReceipt",
                    parameters,
                    SignalJsonContext.Default.SendReceiptParameters,
                    SignalJsonContext.Default.SendMessageResponse,
                    cancellationToken)
                .ConfigureAwait(false);

            if (response == null)
            {
                SignalMessageLog.SendNullResponse(_logger);
                throw new InvalidOperationException("Null response from server");
            }

            SignalMessageLog.ReceiptOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendTypingAsync(
            TypingOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendTypingParameters(
                Account: options.Account,
                Recipients: options.Recipients,
                GroupIds: options.GroupIds,
                Stop: options.Stop);

            var response = await _signalCliClient
                .InvokeMethodAsync(
                    "sendTyping",
                    parameters,
                    SignalJsonContext.Default.SendTypingParameters,
                    SignalJsonContext.Default.SendMessageResponse,
                    cancellationToken)
                .ConfigureAwait(false);

            if (response == null)
            {
                SignalMessageLog.SendNullResponse(_logger);
                throw new InvalidOperationException("Null response from server");
            }

            SignalMessageLog.TypingOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendRemoteDeleteAsync(
            RemoteDeleteOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new RemoteDeleteParameters(
                Account: options.Account,
                TargetTimestamp: options.TargetTimestamp,
                GroupIds: options.GroupIds,
                Recipients: options.Recipients,
                Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf);

            var response = await _signalCliClient
                .InvokeMethodAsync(
                    "remoteDelete",
                    parameters,
                    SignalJsonContext.Default.RemoteDeleteParameters,
                    SignalJsonContext.Default.SendMessageResponse,
                    cancellationToken)
                .ConfigureAwait(false);

            if (response == null)
            {
                SignalMessageLog.SendNullResponse(_logger);
                throw new InvalidOperationException("Null response from server");
            }

            SignalMessageLog.RemoteDeleteOk(_logger, response.TimeStamp);
            return response;
        }

        // ===== signal-cli-api-coverage Wave 7a (polls + messaging-power-user) =====

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendPollCreateAsync(SendPollCreateOptions options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            // §F21 polarity invert: AllowMultipleVotes → noMulti.
            var parameters = new SendPollCreateParameters(
                Account: options.Account,
                Recipients: options.Recipients, GroupIds: options.GroupIds, Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf, NotifySelf: options.NotifySelf,
                Question: options.Question,
                NoMulti: !options.AllowMultipleVotes,
                Options: options.Options);
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendPollCreate", parameters,
                SignalJsonContext.Default.SendPollCreateParameters,
                SignalJsonContext.Default.SendMessageResponse, cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.PollCreateOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendPollVoteAsync(SendPollVoteOptions options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendPollVoteParameters(
                Account: options.Account,
                Recipients: options.Recipients, GroupIds: options.GroupIds, Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf, NotifySelf: options.NotifySelf,
                PollAuthor: options.PollAuthor,
                PollTimestamp: options.PollTimestamp,
                OptionIndexes: options.OptionIndexes,
                VoteCount: options.VoteCount);
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendPollVote", parameters,
                SignalJsonContext.Default.SendPollVoteParameters,
                SignalJsonContext.Default.SendMessageResponse, cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.PollVoteOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendPollTerminateAsync(SendPollTerminateOptions options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendPollTerminateParameters(
                Account: options.Account,
                Recipients: options.Recipients, GroupIds: options.GroupIds, Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf, NotifySelf: options.NotifySelf,
                PollTimestamp: options.PollTimestamp);
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendPollTerminate", parameters,
                SignalJsonContext.Default.SendPollTerminateParameters,
                SignalJsonContext.Default.SendMessageResponse, cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.PollTerminateOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendAdminDeleteAsync(SendAdminDeleteOptions options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendAdminDeleteParameters(
                Account: options.Account,
                GroupIds: options.GroupIds,
                NotifySelf: options.NotifySelf,
                TargetAuthor: options.TargetAuthor,
                TargetTimestamp: options.TargetTimestamp,
                Story: options.Story);
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendAdminDelete", parameters,
                SignalJsonContext.Default.SendAdminDeleteParameters,
                SignalJsonContext.Default.SendMessageResponse, cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.AdminDeleteOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendPinMessageAsync(SendPinMessageOptions options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendPinMessageParameters(
                Account: options.Account,
                Recipients: options.Recipients, GroupIds: options.GroupIds, Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf, NotifySelf: options.NotifySelf,
                PinDuration: options.PinDurationSeconds,
                TargetAuthor: options.TargetAuthor,
                TargetTimestamp: options.TargetTimestamp,
                Story: options.Story);
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendPinMessage", parameters,
                SignalJsonContext.Default.SendPinMessageParameters,
                SignalJsonContext.Default.SendMessageResponse, cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.PinMessageOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendUnpinMessageAsync(SendUnpinMessageOptions options, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(options);
            var parameters = new SendUnpinMessageParameters(
                Account: options.Account,
                Recipients: options.Recipients, GroupIds: options.GroupIds, Usernames: options.Usernames,
                NoteToSelf: options.NoteToSelf, NotifySelf: options.NotifySelf,
                TargetAuthor: options.TargetAuthor,
                TargetTimestamp: options.TargetTimestamp,
                Story: options.Story);
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendUnpinMessage", parameters,
                SignalJsonContext.Default.SendUnpinMessageParameters,
                SignalJsonContext.Default.SendMessageResponse, cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.UnpinMessageOk(_logger, response.TimeStamp);
            return response;
        }

        /// <inheritdoc/>
        public async Task SendMessageRequestResponseAsync(
            string account,
            MessageRequestResponseType type,
            IEnumerable<string>? recipients = null,
            IEnumerable<string>? groupIds = null,
            IEnumerable<string>? usernames = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(account);
            // §F2: enum → lowercase wire string.
            var typeWire = type switch
            {
                MessageRequestResponseType.Accept => "accept",
                MessageRequestResponseType.Delete => "delete",
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown MessageRequestResponseType"),
            };
            await _signalCliClient.InvokeMethodAsync(
                "sendMessageRequestResponse",
                new SendMessageRequestResponseParameters(account, recipients, groupIds, usernames, typeWire),
                SignalJsonContext.Default.SendMessageRequestResponseParameters,
                SignalJsonContext.Default.JsonElement,
                cancellationToken).ConfigureAwait(false);
            SignalMessageLog.MessageRequestResponseOk(_logger, type.ToString());
        }

        /// <inheritdoc/>
        public async Task<SendMessageResponse> SendPaymentNotificationAsync(
            string account,
            string recipient,
            string receiptBase64,
            string? note = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(account);
            ArgumentException.ThrowIfNullOrEmpty(recipient);
            ArgumentException.ThrowIfNullOrEmpty(receiptBase64);
            // Optional client-side: validate base64. Спрощено — upstream'у decode'ить.
            var response = await _signalCliClient.InvokeMethodAsync(
                "sendPaymentNotification",
                new SendPaymentNotificationParameters(account, recipient, receiptBase64, note),
                SignalJsonContext.Default.SendPaymentNotificationParameters,
                SignalJsonContext.Default.SendMessageResponse,
                cancellationToken).ConfigureAwait(false);
            if (response == null) { SignalMessageLog.SendNullResponse(_logger); throw new InvalidOperationException("Null response from server"); }
            SignalMessageLog.PaymentNotificationOk(_logger, response.TimeStamp);
            return response;
        }

        /// <summary>
        /// Перевіряє, що список отримувачів не порожній.
        /// </summary>
        /// <remarks>
        /// A.12: <c>paramName</c> автоматично береться з виразу-аргументу через
        /// <see cref="System.Runtime.CompilerServices.CallerArgumentExpressionAttribute"/>;
        /// викликачу не треба явно передавати ім’я (рефакторинг безпечний).
        /// </remarks>
        private static void ValidateRecipients(
            IEnumerable<IRecipient> recipients,
            [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(recipients))]
            string? paramName = null)
        {
            if (recipients == null || !recipients.Any())
            {
                throw new ArgumentException("Отримувач не може бути порожнім", paramName);
            }
        }

    }
}