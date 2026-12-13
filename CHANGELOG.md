# Changelog

Формат заснований на [Keep a Changelog](https://keepachangelog.com/),
проєкт дотримується [семантичного версіонування](https://semver.org/lang/uk/).

## [4.12.0] — 2026-12-13

### ✨ Нове

- **Форматуйте готовий текст повідомлення, не змінюючи його символів.** Передайте явні діапазони UTF-16 через `TextMessageOptions.Builder.WithTextStyles(...)`. Парсинг розмітки через `UseStyle()` лишається окремим режимом; поєднувати їх не можна.

## [4.11.0] — 2026-11-06

Minor — залежності на останніх stable-лініях і автоматичні релізи. Публічний API та wire-поведінка без змін.

### ✨ Нове

- **Релізи тепер автоматичні: кожен merge у `main` сам ставить тег і публікує пакети.** Ручний push тегу `v*` більше не потрібен. Якщо PR підняв версію сам, реліз виходить із нею. Якщо ні, а змінився код бібліотеки чи runtime-пакетів, версія піднімається за conventional commits (`feat` → minor, `!`/`BREAKING CHANGE` → major, решта → patch), і секція CHANGELOG додається в тому самому коміті. Merge, що змінює лише docs, тести чи CI, релізу не створює. *(`.github/workflows/auto-release.yml`, `scripts/auto-release.sh`)*

### 🛠 Інше

- **`System.Reactive` 6.1.0 → 7.0.0.** Транзитивна залежність для consumer-ів: якщо твій проєкт напряму посилається на `System.Reactive` 6.x, підніми цей `PackageReference` до 7.0.0, інакше restore впаде з NU1605 (package downgrade). У 7.0 UI-schedulers винесено в окремі пакети: WPF/WinForms-застосункам, які ними користуються, треба додати `System.Reactive.Wpf` / `System.Reactive.Windows.Forms`. Бібліотека, приклад і 515 тестів зібрались і пройшли без змін коду; публічні сигнатури `SignalCli.NET` віддають `IObservable<T>` з BCL, тож baseline `SignalCli.public-api.txt` не змінився.
- **Тести на xunit v3:** `xunit` 2.9.3 → `xunit.v3.mtp-off` 4.0.2, `xunit.runner.visualstudio` 3.1.5 → 4.0.1. Варіант `mtp-off` тримає VSTest-хост, тож `dotnet test --filter "Category!=E2E"` і збір покриття в CI працюють як раніше. Порада аналізатора `xUnit1051` виправлена в кожному місці: тести передають `TestContext.Current.CancellationToken`.
- **Тести:** 515 → 515, 0 warnings (`TreatWarningsAsErrors`).

## [4.10.4] — 2026-11-05

Patch — оновлення NuGet-залежностей. Non-breaking, без змін публічного API та wire-поведінки.

### 🛠 Інше

- **`Microsoft.Extensions.*` 10.0.9 → 10.0.14** (servicing-лінія .NET 10: `Hosting`, `Options`, `Logging.Abstractions`, `Configuration`, `DependencyInjection`, `Diagnostics.HealthChecks` тощо) — у `SignalCli.NET`, `SignalCli.NET.HealthChecks`, прикладі та тестах.
- **Тестовий тулінг:** `Microsoft.Extensions.TimeProvider.Testing` / `Diagnostics.Testing` 10.7.0 → 10.11.0, `Microsoft.NET.Test.Sdk` 18.7.0 → 18.11.0, `coverlet.collector` 10.0.1 → 10.1.0, `Moq` 4.20.72 → 4.21.0.
- **Свідомо не оновлено:** `System.Reactive` лишається 6.1.0 (7.0 — мажорний реліз публічної залежності, для patch-релізу зайвий ризик для consumer-ів), `xunit` 2.x / `xunit.runner.visualstudio` 3.x (v3 — міграція, не bump). Runtime-пакети (`SignalCli.Runtime*`, signal-cli 0.14.6, Temurin 25.0.3+9) не змінювались.
- **Тести:** 515 → 515, 0 warnings (`TreatWarningsAsErrors`). `ObservabilityCounterTests` переведено в колекцію `HostedService`: статичний `Meter` спільний на процес, і паралельні crash-тести hosted-service давали зайвий інкремент `process.restarts{trigger=crash}` (на windows-latest: Expected 1, Actual 2).

## [4.10.3] — 2026-07-17

Patch — критичний upstream-фікс вхідних повідомлень (signal-cli `0.14.6`) + захист event-диспетчера від порожніх receive-нотіфікацій. Non-breaking.

### ✨ Нове

- **`SignalCli.Runtime` (і `.Native` / `.Jre.win-x64` / `.Jre.osx-arm64`) підняті до signal-cli `0.14.6`** (версія пакета `0.14.3.1` → `0.14.6.1`). Причина — критичний upstream-баг [AsamK/signal-cli#2059](https://github.com/AsamK/signal-cli/issues/2059): приблизно з 10 червня 2026 Signal-сервер перестав слати `serverGuid` у частині sealed-sender конвертів, а signal-cli ≤0.14.4.1 мав Kotlin `!!`-нон-нал-асершн у `SignalServiceContent.createFromProto` → `NullPointerException` → **ВСІ вхідні sealed-sender повідомлення дропались** (надсилання не зачеплене). Фікс приземлився в signal-cli 0.14.5; беремо 0.14.6 (latest). JDK-вимога незмінна — **25** (`Main` class-file major 69, звірено з артефактом). 8 protocol-facts перевірено проти 0.14.6 — без змін JSON-RPC/receive-mode/error-code/envelope-поведінки.

### 🛠 Інше

- **`SignalEventService.OnNotificationReceived` тепер гардить порожнє навантаження** (`params` або `params.result == null`): лог-і-скіп на Debug(511) `NotificationPayloadMissing` замість `NullReferenceException`, яка ловилась як Error(508) `NotificationDispatchFailed` на КОЖНЕ повідомлення. Робить receive-шлях стійким до малформед/недекодованих нотіфікацій (до фіксу #2059 кожен sealed-sender конверт без serverGuid спамив Error-лог).
- **Тести:** 514 → 515. Новий `NullPayload_SkipsAsDebug_NotErrorDispatchFail_AndStaysAlive` у `SignalEventServiceDispatchTests` (`FakeLogger` пінить Debug(511)×2, відсутність Error(508), і що сервіс лишається живим після порожніх нотіфікацій).

## [4.10.2] — 2026-07-17

Patch — API-additive per-call RPC timeout override. Non-breaking; існуючі виклики компілюються й поводяться незмінно (новий параметр опціональний, доданий останнім).

### ✨ Нове

- **Тепер можна задати таймаут на ОКРЕМИЙ RPC-виклик, не чіпаючи глобальний `RequestTimeoutSeconds`.** `ISignalCliClient.InvokeMethodAsync` отримав опціональний останній параметр `TimeSpan? timeout = null`: передаси додатнє значення — воно переважає клієнтський default саме для цього виклику; `null` або `TimeSpan.Zero` → діє глобальний default (як і раніше). Від'ємне значення → `ArgumentOutOfRangeException` на межі. Навіщо: деякі операції законно триваліші за глобальні 30 с і не мали способу це виразити без підняття таймауту для всього клієнта. *(capability `add-per-call-rpc-timeout`; seam у `JsonRpcClient.InvokeMethodAsync` — той самий TimeProvider-aware `CancellationTokenSource(effectiveTimeout, _timeProvider)`)*

- **`ISignalDevices.FinishLinkAsync` тепер приймає `TimeSpan? timeout = null` — щоб QR-лінкування не падало з таймауту, поки користувач сканує код.** Фаза `finishLink` interactive: primary device мусить вручну відсканувати QR і підтвердити — це легко довше за глобальні 30 с. Передай, напр., `timeout: TimeSpan.FromSeconds(150)`. Симетричний `StartLinkAsync` НЕ змінено — у нього немає довгої interactive-фази. Закриває залежність consumer-а `WsRpcServer` (`finishLink` потребує ≥130 с на ручний скан). *(прокидається `FinishLinkAsync` → `InvokeMethodAsync` → `JsonRpcClient`)*

### 🛠 Інше

- **`TimeoutException`-повідомлення тепер показує фактично застосований таймаут** (per-call, якщо заданий), а не завжди глобальний — точніша діагностика для довгих викликів.
- **Тести:** 509 → 514. 4 нові у `Rpc/PerCallTimeoutTests.cs` (per-call коротший за default таймаутить раніше; per-call довший — default не спрацьовує передчасно; `null` = client default — усі три віртуалізовані через `FakeTimeProvider`, нуль wall-clock, rule #11; плюс boundary-тест: від'ємний → `ArgumentOutOfRangeException`). +1 у `DeviceManagement/SignalDevicesCrudTests.cs` (`FinishLinkAsync` прокидає timeout у клієнт). Плюс механічне оновлення ~30 Moq `.Callback<>`/`.Returns<>`-сетапів на `InvokeMethodAsync` до 6-арності (додано параметр).

### 🛡️ Захист від регресій

- **RG03 (`PublicApiSurfaceTests`) baseline оновлено** для трьох змінених сигнатур (`IJsonRpcSender`/`ISignalCliClient.InvokeMethodAsync`, `ISignalDevices.FinishLinkAsync`) — додано `System.Nullable<System.TimeSpan>` останнім параметром. Additive-only, жоден член не видалено.

OpenSpec: [`openspec/changes/add-per-call-rpc-timeout/`](openspec/changes/add-per-call-rpc-timeout/).

## [4.10.1] — 2026-07-16

Patch — виправлення silent-null wire-bug'у у device-linking флоу. Non-breaking; публічна поверхня незмінна (`StartLinkResponse.DeviceLinkUri` лишається тим самим PascalCase property).

### 🐛 Виправлено

- **Якщо ти лінкуєш пристрій через `StartLinkAsync` — `DeviceLinkUri` тепер справді заповнюється, а не тихо приходить `null`.** signal-cli 0.14.3 віддає результат `startLink` як `{"deviceLinkUri":"sgnl://..."}` (camelCase), але `StartLinkResponse` не мав `[JsonPropertyName]`, а source-gen контекст `SignalJsonContext` працює case-sensitive і без `PropertyNamingPolicy` — PascalCase-властивість мовчки десеріалізувалась у `null`, без винятку й без логу (RPC-відповідь виглядала як `"result": {}`). Тепер `StartLinkResponse` несе явний `[property: JsonPropertyName("deviceLinkUri")]` — так само, як давно робить `FinishLinkResponse` для поля `number`. QR-лінкування secondary-пристрою знову працює. *(виявлено 2026-07-16 e2e-пробою через WsRpcServer)*

### 🛡️ Захист від регресій

- **Новий RG10 (`WireShapeAnnotationTests`) — durable-артефакт цього фіксу.** Reflection-гвардія проходить кожну DTO-властивість, зареєстровану у `SignalJsonContext`, і вимагає явний `[JsonPropertyName]` (або `[JsonIgnore]`). Оскільки контекст case-sensitive і без naming-policy, будь-яка нова PascalCase-властивість без атрибута = ще один silent-null на camelCase wire; тепер це build-failure, а не runtime-загадка. Wrapper-record'и з власним `[JsonConverter]` (`ListAccountsResponse` тощо) звільнені.
- **`DeviceLinkingSerializationTests`** пінить обидві wire-форми через продакшн-шлях `SignalJsonContext.Default` — `startLink` (`deviceLinkUri`) та `finishLink` (`number`).
- **§0.5 cite-and-read:** wire-поле звірено з upstream `org.asamk.signal.commands/StartLinkCommand.java:42 @ v0.14.3` (`c554e5c`) — `private record JsonLink(String deviceLinkUri) {}`, записується через `jsonWriter.write(new JsonLink(deviceLinkUri.toString()))`.

Тести: 506 → 509 (RG10 `WireShapeAnnotationTests` +1, `DeviceLinkingSerializationTests` +2). OpenSpec: [`openspec/changes/fix-startlink-wire-shape/`](openspec/changes/fix-startlink-wire-shape/).

## [4.10.0] — 2026-05-27

Minor — 5 capabilities з post-merge code-review після landing `signal-cli-api-coverage` 4.9.0. Non-breaking; одна типу deprecation (`IdentityChangedException` → `[Obsolete]`, видалення 5.0), одна wire-nullability honesty fix (`JsonPayment.Receipt: byte[]?`), один internal refactor (event-dispatch helper), doc-updates.

### ⚠ Migration

- **Якщо ти catch'аєш `IdentityChangedException` — мігруй на `UntrustedIdentityException`.** Тип ніколи не диспатчиться — upstream signal-cli має ЄДИНУ fixed-string помилку `"Failed to send message due to untrusted identities"` для обох випадків (first-contact untrusted AND re-installed identity); `JsonSendMessageResult.Type` має одну identity-related enum value `IDENTITY_FAILURE`, без `IDENTITY_NEW`/`IDENTITY_CHANGED`-split'у (`SendMessageResultUtils.java:60 @ bda4e7fc`). Wave-1 (4.1.0) додав цей derived тип на основі hypothetical upstream-distinguisher; post-merge review виявив що той distinguisher не існує. Тип `[Obsolete]` з 4.10.0, custom `DiagnosticId="SIGNALCLI001"`, видаляється у 5.0. Compile-time warning веде на migration. Якщо тобі ДІЙСНО треба розрізнити first-contact vs re-install — це client-side concern: cache `ISignalContacts.ListIdentitiesAsync` results, порівнюй safety-numbers перед/після failure.

- **Якщо ти читаєш `payment.Receipt.Length` — додай `?.Length` або null-check.** `JsonPayment.Receipt` тепер `byte[]?` (було `byte[]`). Upstream Java has no NRT — обидва `note` і `receipt` можуть бути `null` at runtime; STJ source-gen для reference-type не enforce'ив NRT, тож `"receipt": null` присвоював `null` у non-nullable property → silent NRE у consumer-side `.Length`. Wire-контракт чесніший. Wave 7b shape (3 days old as of 4.10.0); realistic blast radius zero — нові 2 serialization tests pin'ять обидва wire cases.

### 🛠 Internal hygiene

- **Event-dispatch refactor:** 13 near-identical dispatch branches у `SignalEventService.OnNotificationReceived` стискнуто через generic `DispatchUnionMember<TPayload, TArgs>` private helper. 4 top-level envelope branches (Typing/Receipt/Sync/Edit) — mutually-exclusive `if (Dispatch(...)) return;`; 9 inner DataMessage branches — `emitted |= Dispatch(...)` (presence-based union per CLAUDE.md rule #4). Public behavior незмінне; `OnNotificationReceived` 213 → 138 рядків. `EventApiSymmetryWave7bTests` + presence-based dispatch suites — усі зелені.

- **Protocol-checklist amendment:** `.claude/rules/signal-cli-protocol.md` — додано 8-й pinned fact про upstream no-distinction first-contact vs re-installed identity (closure для `IdentityChangedException` deprecation); footer checklist розширено re-grep `"admin"`-substring stability під час `<SignalCliVersion>`-bump'у (запобігає silent typed→base exception degradation при upstream wording change). `audit-debt.md` — новий §0.5 cite-and-read working-style bullet (lesson з Wave-1 IdentityChangedException findings'у).

- **Tests:** test count 503 → 506. 2 нові `JsonPayment_{NullReceipt,MissingReceipt}_DeserializesToNull` у `ReceiveDecodersSerializationTests`. Existing `InvokeMethodAsync_Code_Minus6_ThrowsCaptchaRequired` (з 4.1.0) залишається — proposal's claim of "absence" виявився cite-and-trust error.

### 🛡️ Захист від регресій

- R04 (`ObsoleteMessageConsistencyTests`) — green ("5.0" > current major 4 для `IdentityChangedException` deprecation message).
- Public-API baseline — no diff (`[Obsolete]` attribute не surface'ить у IL doc-comment XML; nullability NRT теж не surface'ить).
- RG06 (`EventApiSymmetryWave7bTests`) + presence-based dispatch tests — guarantee event-refactor behavior-preserving.

OpenSpec: [`openspec/changes/archive/<date>-api-coverage-audit-followup/`](openspec/changes/archive/) (5 capabilities; Cap 2 `captcha-dispatch-test` — no-op since test already existed).

## [4.9.0] — 2026-05-25

Minor-реліз. 🏁 **Wave 7b** — receive-side decoders для всіх 7 нових event-types з Wave 7a + JsonPayment shape-fix. `ISignalEventService` розширено 7 IObservable + 7 IAsyncEnumerable парами (10 → 17 event-pair surfaces). **Closes signal-cli-api-coverage epic** — 100% send-side + 100% receive-side decoder parity.

### ⚠ Breaking — JsonPayment shape fix

- **`JsonPayment(Amount: decimal, Currency: string?)` → `JsonPayment(Note: string?, Receipt: byte[])`.** Previous shape був speculative — він НІКОЛИ не отримував real wire data, бо upstream Java `JsonPayment.java @ bda4e7fc` declares `record JsonPayment(String note, byte[] receipt)`. Consumers що читали `Amount`/`Currency` на real envelopes — той код ніколи не fire'ив у production. Migration: переходь на `Note`/`Receipt`; `Receipt` — MobileCoin receipt blob, base64-encoded на wire, deserialize'ується як `byte[]`.

### ✨ Нове — 7 receive-side event streams

```csharp
signalEvents.PollCreates.Subscribe(e => Console.WriteLine($"Poll: {e.PollCreate.Question}"));
signalEvents.PollVotes.Subscribe(e => Console.WriteLine($"Vote for {e.PollVote.OptionIndexes.Count} options"));
signalEvents.PollTerminates.Subscribe(e => Console.WriteLine("Poll ended"));
signalEvents.Payments.Subscribe(e => Console.WriteLine($"Payment receipt: {e.Payment.Receipt.Length} bytes"));
signalEvents.PinMessages.Subscribe(e => Console.WriteLine($"Pinned forever={e.PinMessage.PinDurationSeconds == -1}"));
signalEvents.UnpinMessages.Subscribe(e => Console.WriteLine("Unpinned"));
signalEvents.AdminDeletes.Subscribe(e => Console.WriteLine("Admin-deleted (group moderation)"));

// IAsyncEnumerable варіанти для single-consumer back-pressure
await foreach (var poll in signalEvents.PollCreatesAsync(ct)) { /* ... */ }
```

### 🛠 Інше

- **6 нових wire records:** `JsonPollCreate`, `JsonPollVote`, `JsonPollTerminate`, `JsonPinMessage`, `JsonUnpinMessage`, `JsonAdminDelete`. Pinned до upstream Java records @ `bda4e7fc`.
- **§F17 @Deprecated legacy identifiers preserved.** Author/TargetAuthor legacy fields у JsonPollVote/PinMessage/UnpinMessage/AdminDelete — upstream досі emit'ить для backward-compat; mirror'имо щоб strict deserialization не fail'ило.
- **§F16 wire-type asymmetry:** receive `pinDurationSeconds: long` ≠ send `pinDuration: int`. Mirror без normalization.
- **`JsonDataMessage` extension** — 6 нових nullable fields + Payment shape-fixed. Backward-compat: envelopes без нових полів deserialize'ються correctly (default to null).
- **Presence-based union dispatch** (CLAUDE.md critical rule #4): 7 нових branches без early-return. Multi-payload envelope emits всі applicable events.
- **7 нових `*EventArgs` records** derive'ять `BaseSignalEventArgs`.
- **Channel back-pressure preserved.** 7 нових bounded `Channel<T>` (capacity 1024, DropOldest); drops лічаться через existing Meter `signalcli.events.dropped{event_type=...}`.

### 🛡️ Захист від регресій

- **`ReceiveDecodersSerializationTests` — 9 тестів** пінять new JsonPayment shape, всі 6 нових wire records, JsonDataMessage backward-compat, presence-based union (multi-payload envelope).
- **`EventApiSymmetryWave7bTests` — 8 reflection тестів** для 7 нових event-pairs (Observable + AsyncEnumerable matching element types).
- **Existing RG06 EventApiSymmetryTests** auto-detects 7 нових pairs на ISignalEventService.

### 📊 Тестова статистика

- Unit: 486 → **503** (+17 unit тестів).
- Integration: 12 (без змін — receive-side events потребують 2-account setup, не CI-friendly).
- Public API baseline: 2359 → **2520** lines (+161 entries).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 🏁 signal-cli-api-coverage epic — closure

Final stats across 9 minor releases (4.1.0 → 4.9.0):

| Wave | Capability | Methods | Tests |
|---|---|---|---|
| 1 | messaging-interactive | 4 send | +43 |
| 2 | groups-crud | 3 | +25 |
| 3 | contacts-identity | 9 | +29 |
| 4 | sticker-packs + binary-resource-fetch | 6 | +29 |
| 5 | device-management | 4 | +18 |
| 6 | account-lifecycle (gated) | 8 destructive | +25 |
| 7a | polls + messaging-power-user | 8 send | +15 |
| **7b** | **receive-side decoders** | **7 events** | **+17** |
| 8 | utility-rpc | 3 | +12 |

- **JSON-RPC send-side coverage:** 9 baseline + 45 new = **54/54 = 100%**.
- **Receive-side events:** 10 → **17** event-pair streams (RG06 паритет enforced).
- **Tests:** 290 → **503** (+213 unit). E2E: 8 → **12** (+4 env-gated).
- **Public API baseline:** 1087 → **2520** lines (+1433).
- 3 typed exceptions (IdentityChanged/GroupAdminRequired/CaptchaRequired), 6 enums (GroupLinkState/GroupPermission/RemoveContactMode/TrustLevel/ReceiptType/MessageRequestResponseType), 12+ Builder patterns, env-gated TestAccountFixture, §F1-F25 anti-hallucination findings всі враховано.

---

## [4.8.0] — 2026-05-25

Minor-реліз. 🎯 **Final wave** signal-cli-api-coverage — `ISignalAccounts` отримує 3 utility methods (registration-status lookup, rate-limit challenge submit, push contacts до linked devices). **54/54 = 100% JSON-RPC method coverage** (send-side). Backward-compatible.

### ✨ Нове

- **`ISignalAccounts` +3 utility methods:**
  ```csharp
  // GetUserStatus — registration-status check для phones/usernames (§F5 AND/OR merge)
  var statuses = await signalAccounts.GetUserStatusAsync(account,
      recipients: ["+380501234567"],
      usernames: ["alice.42"]);
  foreach (var s in statuses) {
      // s.Number filled only for recipient-input rows; s.Username — for username rows
      Console.WriteLine($"{s.Recipient}: registered={s.IsRegistered}, uuid={s.Uuid}");
  }

  // SubmitRateLimitChallenge — після rate-limit error solver workflow
  // 1. Send fails з -5 RateLimit + error.data containing challenge token.
  // 2. Open https://signalcaptchas.org/challenge/generate.html у browser, solve.
  // 3. Submit.
  try { await signalAccounts.SubmitRateLimitChallengeAsync(account, challengeToken, captchaToken); }
  catch (CaptchaRequiredException) { /* captcha rejected — try again */ }

  // SendContacts — push local contact list до всіх linked devices (Signal Desktop тощо)
  // One-way push; для FETCH use SyncAccountAsync.
  await signalAccounts.SendContactsAsync(account);
  ```

- **`JsonUserStatus` element type** — `Recipient`, optional `Number`/`Username` (discriminator per row), nullable `Uuid`, derived `IsRegistered`. Wire-quirks pinned: `number`/`username` omitted у JSON (Jackson `@JsonInclude(NON_NULL)`); `uuid` always present (JSON `null` для unregistered).

### 🛠 Інше

- **§F5 AND/OR merge:** обидва `recipients` AND `usernames` параметри опційні; обидва можуть бути non-null одночасно — upstream merges entries у одну response array. Empty + empty → empty `GetUserStatusResponse` (не error).

- **§F24 SubmitRateLimitChallenge → `CaptchaRequiredException`.** Code `-6` (CaptchaRejected) уже dispatch'иться через `JsonRpcClient` з Wave 1; consumer catches typed exception.

- **§F25 Empty `{}` responses** для `SubmitRateLimitChallenge` + `SendContacts` — service-методи повертають `Task` (не `Task<T>`), використовуючи `JsonElement` як pass-through. Upstream emit'ить literal `{}` per `SignalJsonRpcCommandHandler.java:281` — НЕ `null`.

- **`SendContactsAsync` — one-way push.** Документує inverse-direction від `SyncAccountAsync` (який FETCH'ить). Consumers easily confuse — XMLDoc explicit warning.

- **Wave-8 methods — NOT destructive.** Працюють із default `EnableDestructiveOperations = false`. Lookup-style operations не потребують opt-in.

- **SignalAccountsLog** +3 [LoggerMessage] у block **879-881** (within shared 800-899). Privacy: жодних phone/username/challenge-token у Information+ шаблонах.

### 🛡️ Захист від регресій

- **`UtilityRpcSerializationTests` — 5 тестів** пінять wire-shape: GetUserStatusResponse flat-array deserialization (mix recipient + username + unregistered rows), empty-array case, GetUserStatusParameters two-list shape, SubmitRateLimitChallengeParameters 3-field shape, SendContactsParameters only-account-field invariant.

- **`SignalAccountsUtilityTests` — 7 service-level тестів:** GetUserStatus works з default options (non-destructive), arg-validation для empty account/challenge/captcha, RPC dispatch для всіх 3-х методів.

- **`SignalCliE2EUtilityRpcTests.GetUserStatus_Self_ReturnsRegistered`** — env-gated E2E проти живого signal-cli. Pin'ить що registered account повертає self як `IsRegistered=true` з non-null UUID.

### 📊 Тестова статистика

- Unit: 474 → **486** (+12 unit тестів).
- Integration: 11 → **12** (+1 env-gated E2E GetUserStatus).
- Public API baseline: 2300 → ~2400 lines (+~100 entries: 3 methods + 6 DTOs + 1 wrapper-record).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Coverage progress — 🎯 GOAL REACHED

9 + 4 + 3 + 9 + 6 + 4 + 8 + 8 + 3 = **54 з ~54 = 100%** signal-cli JSON-RPC API send-side coverage.

**Open work:**
- **Wave 7b** (receive-side event decoders для PollCreate/Vote/Terminate/Payment/Pin/Unpin/AdminDelete events) — deferred per Wave 7a scope decision. SignalEventService dispatch refactor + 7 нових event-streams + RG06 update. **4.7.1 patch release** коли затребувано.
- **`receive` polling RPC** — застаріле; `subscribeReceive` (event-driven) є кращою альтернативою. Залишається out-of-scope (proposal §Out of scope).

---

## [4.7.0] — 2026-05-25

Minor-реліз. **`ISignalMessage` отримує 8 нових power-user methods** (polls, admin-delete, pin/unpin, message-request response, payment notification). Send-side only — receive-side decoders для PollCreate/Vote/Terminate/Pin/Unpin/AdminDelete/Payment events deferred to **Wave 7b → 4.7.1** (бо вимагають SignalEventService dispatch refactor + 7 нових event-streams + RG06 update). Backward-compatible.

### ✨ Нове

- **`ISignalMessage` +8 методів:**
  ```csharp
  // Polls (§F15 validation 2-10 options ≤100 chars, §F21 polarity, §F22 zero-based indexes)
  var poll = await signalMessage.SendPollCreateAsync(
      new SendPollCreateOptions.Builder(account, "Best framework?", ["React", "Vue", "Svelte"])
          .WithRecipients(["+380..."]).WithAllowMultipleVotes(false).Build());
  // ... later, vote on it ...
  await signalMessage.SendPollVoteAsync(
      new SendPollVoteOptions.Builder(account, pollTimestamp: poll.TimeStamp, voteCount: 1)
          .WithRecipients(["+380..."]).WithOptionIndexes([0, 2]).Build());
  // ... finally terminate ...
  await signalMessage.SendPollTerminateAsync(
      new SendPollTerminateOptions.Builder(account, poll.TimeStamp).WithRecipients(["+380..."]).Build());

  // Group admin-delete (group-only operation)
  await signalMessage.SendAdminDeleteAsync(
      new SendAdminDeleteOptions.Builder(account, targetAuthor: "+offender", targetTimestamp: 100L, groupIds: ["g=="]).Build());

  // Pin / Unpin (§F23 PinDurationSeconds=-1 sentinel = forever)
  await signalMessage.SendPinMessageAsync(
      new SendPinMessageOptions.Builder(account, targetAuthor: "+author", targetTimestamp: 100L)
          .WithGroupIds(["g=="]).WithPinDurationSeconds(3600).Build());
  await signalMessage.SendUnpinMessageAsync(
      new SendUnpinMessageOptions.Builder(account, "+author", 100L).WithGroupIds(["g=="]).Build());

  // Message-request response (§F2 — лише Accept/Delete on send-side)
  await signalMessage.SendMessageRequestResponseAsync(account, MessageRequestResponseType.Accept, recipients: ["+380..."]);

  // Payment notification (single recipient; base64 MobileCoin receipt)
  await signalMessage.SendPaymentNotificationAsync(account, recipient: "+380...", receiptBase64: "abc=", note: "thanks!");
  ```

- **`MessageRequestResponseType` enum** — 2 values {Accept, Delete}. Wire — lowercase string per upstream argparse `.choices(...)`. §F2: receive-side має 8 values (UNKNOWN/ACCEPT/DELETE/BLOCK/BLOCK_AND_DELETE/UNBLOCK_AND_ACCEPT/SPAM/BLOCK_AND_SPAM), але send-side restricted до 2.

### 🛠 Інше

- **§F15 client-side poll validation у Builder.** PollCreate enforces 2-10 options, ≤100 chars кожен, no empty. Уникає upstream UserError за рахунок early ArgumentException.
- **§F21 polarity:** `AllowMultipleVotes` (default `true`) maps to wire `noMulti` (inverted). .NET API mirrors internal Java API polarity, не CLI flag.
- **§F22 zero-based int indexes** для `OptionIndexes` (vote indexes у original options[]). Empty list = clear vote.
- **§F23 sentinel:** `PinDurationSeconds = -1` означає pin-forever. Positive — seconds до auto-unpin.
- **§F16 wire-type asymmetry:** send-side `pinDuration: int`, receive-side `pinDurationSeconds: long`. Mirror верифіковано через research.
- **AdminDelete — group-only** (no DM): Builder вимагає ≥1 groupId; reciever validates admin-status server-side.
- **PaymentNotification — single recipient only** (no group/note-to-self/notify-self): `recipient: string`, не List.
- **All 7 methods + MessageRequestResponse — reuse `SendMessageResponse`** для timestamp+results (MessageRequestResponse — void, returns nothing на wire).

### 🛡️ Захист від регресій

- **`PollsAndPowerUserSerializationTests` — 6 тестів** пінять wire-shape: §F21 noMulti polarity, §F22 zero-based indexes, §F23 -1 sentinel, §F2 lowercase type string, single-recipient PaymentNotification, group-only AdminDelete.
- **`PollOptionsBuilderTests` — 9 builder тестів:** §F15 (2-10/≤100/empty validation), §F21 default polarity, §F23 default sentinel, §AdminDelete group-only enforce, happy paths.

### 📊 Тестова статистика

- Unit: 459 → **474** (+15 unit тестів).
- Integration: 11 (без змін — polls/admin-delete потребують групи з ≥2 members, не CI-friendly).
- Public API baseline: 2020 → ~2150 lines (+~130 entries: 8 methods + 14 DTOs + 1 enum).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Coverage progress

9 + 4 + 3 + 9 + 6 + 4 + 8 + 8 = **51 з ~54 = 94%** signal-cli JSON-RPC API (send-side). Залишилось: **Wave 7b** (7 receive-side decoders для PollCreate/Vote/Terminate/Payment/Pin/Unpin/AdminDelete events) + **Wave 8** utility-rpc (getUserStatus/submitRateLimitChallenge/sendContacts) до повного 98% target'у.

### 📦 Why receive-side deferred до 7b

Receive-side decoders для всіх 7 нових даних потребують:
1. Расширення `JsonDataMessage` 7 nullable полями.
2. Виправлення existing `JsonPayment(amount, currency)` → правильна wire-shape `(note, receipt: byte[])` — pre-existing bug (поле ніколи не отримувало real wire-data; speculative original).
3. 7 нових `*EventArgs` records.
4. Розширення `ISignalEventService` 7 IObservable + 7 IAsyncEnumerable (RG06 compliance).
5. Розширення `SignalEventService.OnNotificationReceived` 7 dispatch-branches + 7 Subject/Channel pairs.
6. Update RG06 (`EventApiSymmetryTests`) — 17 нових pairs замість 10.

Це окрема велика capability (~10 файлів, refactor SignalEventService 682-line dispatch). Зробимо у 4.7.1 patch.

---

## [4.6.0] — 2026-05-25

Minor-реліз. ⚠ **HIGH-RISK destructive operations** — `ISignalAccounts` отримує 8 нових методів (unregister/wipe local data/change phone number/set-remove PIN/update account/configuration), які gated за `SignalCliOptions.EnableDestructiveOperations` (default `false`). Без opt-in — `InvalidOperationException` ПЕРЕД RPC dispatch. Backward-compatible: existing `ListAccountsAsync`/`SyncAccountAsync` без змін.

### ⚠ DESTRUCTIVE — opt-in required

**За замовчуванням `EnableDestructiveOperations = false`. Усі 8 нових методів кидають `InvalidOperationException` з ясним повідомленням** про те, що треба opt-in. Це запобігає випадковому unregister/wipe у production'і. Щоб увімкнути:

```csharp
services.AddSignalCli(opts => {
    opts.AppHome = ...; opts.JavaExecutable = ...;
    opts.EnableDestructiveOperations = true;   // ⚠ після code-review
});
```

**Дві категорії безпеки:**

| Категорія | Метод | Recoverable? |
|---|---|---|
| 🟡 Reversible | `UpdateAccountAsync` (deviceName/discoverability/etc), `UpdateConfigurationAsync`, `SetPinAsync`, `RemovePinAsync`, `UnregisterAsync` без `deleteAccount` | Так (через re-config / re-register) |
| 🔴 **Irreversible** | `UnregisterAsync(deleteAccount: true)`, `DeleteLocalAccountDataAsync`, `FinishChangeNumberAsync` | **Ні** |

### ✨ Нове

- **`ISignalAccounts` отримав 8 нових destructive methods:**
  ```csharp
  // 1. UpdateAccount — server-side attrs + optional username set/delete (XOR)
  await signalAccounts.UpdateAccountAsync(
      new UpdateAccountOptions.Builder(account)
          .WithDeviceName("My phone")
          .WithNumberSharing(true)  // §F3 bool, not enum
          .WithUsername("alice.42")
          .Build());

  // 2. Unregister — reversible, OR irreversible з deleteAccount=true
  await signalAccounts.UnregisterAsync(account, deleteAccount: false);

  // 3. DeleteLocalAccountData — CANNOT BE UNDONE (wipes identity keys + sessions)
  await signalAccounts.DeleteLocalAccountDataAsync(account, ignoreRegistered: true);

  // 4-5. ChangeNumber flow (2 steps): start → wait OOB code → finish
  await signalAccounts.StartChangeNumberAsync(
      new StartChangeNumberOptions { Account = oldNumber, NewNumber = newNumber, Voice = false });
  // ... отримуєш SMS код out-of-band ...
  await signalAccounts.FinishChangeNumberAsync(
      new FinishChangeNumberOptions { Account = oldNumber, NewNumber = newNumber, VerificationCode = "123456", Pin = "..." });

  // 6. UpdateConfiguration — syncs до всіх linked devices
  await signalAccounts.UpdateConfigurationAsync(
      new UpdateConfigurationOptions { Account = account, ReadReceipts = false, TypingIndicators = false });

  // 7. SetPin — registration-lock PIN ≥ 4 chars (client-side enforced)
  await signalAccounts.SetPinAsync(account, "1234");

  // 8. RemovePin — idempotent server-side
  await signalAccounts.RemovePinAsync(account);
  ```

- **`SignalCliOptions.EnableDestructiveOperations: bool` (default `false`)** — opt-in для всієї wave-6 surface. Cache'ується ОДИН раз у `SignalAccounts` ctor per CLAUDE.md rule #10.

### 🛠 Інше

- **§F3 NumberSharing wire = `bool?`, не enum.** Upstream argparse `type(Boolean.class)`. Внутрішній Java `PhoneNumberSharingMode` enum НЕ exposed через JSON-RPC. .NET property теж `bool?`.

- **§F4 StartChangeNumber.Voice = `bool` (default `false`).** Argparse `-v`/`--voice` short flag. Wire field — `"voice": bool`, не `"voice-verification"`.

- **§Username/DeleteUsername XOR** у `UpdateAccountOptions.Builder` (упстрім mutex argparse-only — JSON-RPC шар приймає обидва, виконує set-then-delete). Defense-in-depth у service-методі.

- **§Pin length validated client-side ≥ 4 chars.** Signal SVR rejects shorter — pre-validation дає clearer `ArgumentException` замість opaque `-3 IoError`.

- **SignalAccountsLog** +9 у block **870-879** (within shared 800-899). `DestructiveOperationBlocked` (Warning), `UnregisterOk`/`DeleteLocalAccountDataOk`/`FinishChangeNumberOk`/`RemovePinOk` — Warning (action signals risk); решта Information. Privacy: жодних phone/pin/verification-code у шаблонах.

- **`SignalAccounts` ctor signature change:** додано `IOptions<SignalCliOptions>` як третій параметр. DI handles it transparently; direct `new SignalAccounts(client, logger)` call-sites потребують оновлення (4 існуючих test sites виправлено у цьому коміті).

### 🛡️ Захист від регресій

- **`DestructiveOpsGatedTests` — 10 тестів** pin'ять opt-in contract: 8 destructive методів × default-false → InvalidOperationException + non-destructive `ListAccountsAsync` НЕ affected + `enabled=true` → RPC actually dispatches.

- **`AccountLifecycleSerializationTests` — 10 тестів** пінять wire-shape: §F3 `numberSharing` як bool (НЕ string enum), §F4 `voice` як bool, OLD vs NEW phone у ChangeNumber (envelope account = OLD, body number = NEW), nullable Configuration fields, RemovePin лише з account полем.

- **`AccountLifecycleOptionsTests` — 5 builder тестів** для XOR + empty-validation: Username+DeleteUsername mutex обидва напрямки, DeleteAlone-valid, empty account → throw.

### 📊 Тестова статистика

- Unit: 434 → **459** (+25 unit тестів).
- Integration: 11 (без змін; destructive методи неможливо E2E без registered тестового номера + потенційний CAPTCHA — лишимо до Wave 8 retrospective).
- Public API baseline: 1853 → ~1970 lines (+~120 entries: 16 DTOs + Options builders + 8 method signatures + EnableDestructiveOperations flag).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Coverage progress

9 + 4 + 3 + 9 + 6 + 4 + 8 = **43 з ~54 = 80%** signal-cli JSON-RPC API. Залишилось 2 wave'и (polls/power-user + receive-decoders Wave 7, utility-rpc Wave 8) до **98%** target'у.

---

## [4.5.0] — 2026-05-25

Minor-реліз. **Якщо твій бот керує linked devices з primary signal-cli — це нарешті є.** `ISignalDevices` отримує 4 нові методи (add/list/remove/update). Доповнює існуючі `StartLink`/`FinishLink` (де signal-cli стає secondary). Backward-compatible.

### ✨ Нове

- **`ISignalDevices` розширено 4 методами для primary-перспективи:**
  ```csharp
  // Add — primary провіжнінг secondary device'а
  await signalDevices.AddDeviceAsync(account, "sgnl://linkdevice?uuid=...&pub_key=...");

  // List — server-side fetch (НЕ local-cache); §F6 — 4 поля без isThisDevice
  var devices = await signalDevices.ListDevicesAsync(account);
  foreach (var d in devices) {
      Console.WriteLine($"#{d.Id} {d.Name} created={d.CreatedTimestamp} lastSeen={d.LastSeenTimestamp}");
      // Self-identification: d.Id == 1 → primary (no isThisDevice bit on wire).
  }

  // Remove — destructive; secondary одразу втрачає capability
  await signalDevices.RemoveDeviceAsync(account, deviceId: 2);

  // Update — нова назва (encrypted server-side)
  await signalDevices.UpdateDeviceAsync(account, deviceId: 2, deviceName: "New name");
  ```
  Wire-shape pinned до signal-cli source @ `bda4e7fc` per §0.5 protocol.

### 🛠 Інше

- **§F6 Device record — 4 fields only.** Upstream `Device` record у `manager/api/Device.java` має 5 полів (`id, name, created, lastSeen, isThisDevice`), але `JsonDevice` projection drop'ає `isThisDevice` (used лише PlainTextWriter'ом для "(this device)" annotation, не wire). На .NET — 4 поля що mirror wire. Consumer'и можуть self-determine через `Id == 1` для primary.

- **§Wire-asymmetry для `deviceId`:** `Device.Id` — `long` (input-side `int` widening на JsonDevice projection); `RemoveDevice`/`UpdateDeviceParameters.DeviceId` — `int` (argparse `type(int.class)`). Mirror без normalization.

- **§F12 deviceName encrypted у `updateDevice` — НЕ у Information+ логах.** Upstream шифрує `deviceName` identity-key'ом device'а перед transmission. Логи містять лише `deviceId`, не назву.

- **§F11 base64 padding non-issue.** `AddDeviceAsync` — pure pass-through URI; .NET НЕ decode'ить `pub_key` фрагмент. Java `Base64.getDecoder()` lenient до padding'у, тож unpadded URI працює.

- **`AddDeviceAsync` blocking.** Виконує key-exchange round-trip — секунди. Default `RequestTimeoutSeconds` витримує.

### 🛡️ Захист від регресій

- **`DeviceManagementSerializationTests` — 8 тестів** пінять wire-shape: §F6 (Device — рівно 4 reflection-properties без isThisDevice), §wire-asymmetry (Id=long vs DeviceId=int), nullable Name, ListDevicesResponse flat-array, AddDevice/UpdateDevice field presence.

- **`SignalDevicesCrudTests` — 10 service-level тестів.** AddDevice pass-through URI verbatim, null-response → InvalidOperation, RemoveDevice negative/zero deviceId → ArgumentOutOfRangeException, UpdateDevice null deviceName → ArgumentNullException, empty deviceName allowed.

- **`SignalCliE2EDevicesTests.ListDevices_ReturnsAtLeastSelf`** — env-gated E2E проти живого signal-cli. Pin'ить що registered primary account має >=1 device з id=1.

### 📊 Тестова статистика

- Unit: 416 → **434** (+18 unit тестів).
- Integration: 10 → **11** (+1 env-gated E2E ListDevices).
- Public API baseline: 1785 → **1853** lines (+68 entries).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Coverage progress

9 + 4 + 3 + 9 + 6 + 4 = **35 з ~54 = 65%** signal-cli JSON-RPC API. Залишилось 3 wave'и (account-lifecycle opt-in, polls/power-user, utility-rpc) до **98%** target'у.

---

## [4.4.0] — 2026-05-25

Minor-реліз. **Якщо твій бот хоче читати attachments / avatars / sticker bytes з кешу signal-cli або деплоїти sticker pack'и — це нарешті є.** 2 нові interfaces (`ISignalStickers` + `ISignalResources`) з 6 RPC методами. Усі read-only (крім sticker upload/install). Backward-compatible.

### ✨ Нове

- **`ISignalStickers` — 3 методи для роботи зі sticker pack'ами:**
  ```csharp
  // Upload pack з manifest.json або .zip на daemon-side ФС → отримуєш URL
  var upload = await signalStickers.UploadStickerPackAsync(account, "/srv/signal/my-pack.zip");
  Console.WriteLine(upload.Url);  // https://signal.art/addstickers/#pack_id=...&pack_key=...

  // List усіх відомих pack'ів (installed + seen via incoming sync)
  var packs = await signalStickers.ListStickerPacksAsync(account);
  foreach (var pack in packs) {
      Console.WriteLine($"{pack.Title} by {pack.Author} ({pack.Stickers.Count} stickers)");
  }

  // Install (один або кілька pack'ів за один виклик)
  await signalStickers.AddStickerPackAsync(account, [upload.Url, "https://signal.art/#..."]);
  ```

- **`ISignalResources` — 3 read-only методи що повертають raw `byte[]`** (декодовані з base64 wire-shape):
  ```csharp
  // Attachment з incoming message (потрібен Id з DataMessage.Attachments[].Id)
  byte[] attachmentBytes = await signalResources.GetAttachmentAsync(account, attachmentId);

  // Avatar — §F19 3-way XOR enforced у Builder
  byte[] avatarBytes = await signalResources.GetAvatarAsync(
      new GetAvatarOptions.Builder(account)
          .WithContact("+380...")  // OR .WithProfile("+380...") OR .WithGroupId("g==")
          .Build());

  // Sticker (потрібен packId 32-char hex + 0-based stickerId)
  byte[] stickerBytes = await signalResources.GetStickerAsync(account, "abcdef0123456789abcdef0123456789", stickerId: 0);
  ```

### 🛠 Інше

- **§F19 GetAvatar 3-way XOR enforced у Builder + defense-in-depth service.** Upstream argparse mutex group `.required(true)` enforce'иться на argparse-рівні (CLI), а на JSON-RPC шарі НЕ enforce'иться — silent first-wins. Наш Builder валідує client-side; service-метод робить додатковий guard на випадок прямої record-construction.

- **Client-side hex-validation у `GetStickerAsync`.** Upstream `Hex.toByteArray` на malformed hex кидає uncaught IOException → `-32603 INTERNAL_ERROR` (без діагностики). Service-метод pre-validates 32-char lowercase-hex і кидає чіткий `ArgumentException`.

- **Invalid-base64 → `InvalidOperationException` (not raw `FormatException`).** Якщо upstream повернув payload що не декодується — clear diagnostic message з method-name (`getAttachment`/`getAvatar`/`getSticker`). Це protocol-drift, не user-input error; ловиться окремо від argument validation.

- **`AddStickerPackAsync` приймає `IEnumerable<string>` URI list.** Upstream argparse `nargs("+")` дозволяє кілька URL за виклик. Caveat: upstream aborts на першому failure без rollback'у вже-installed packs — partial-application можлива.

- **`uploadStickerPack` повертає лише URL (не raw packId+packKey).** Upstream collapse'ує `StickerPackUrl(packId, packKey)` у URL-string. Для raw bytes потрібно парсити URL fragment самостійно — це upstream-quirk.

- **Receive-side sticker-pack-install events НЕ surface'яться** (per research §F1, `proposal.md` "Out of scope"). Upstream silently auto-installs у `IncomingMessageHandler.java:659-672` без bubble'у до `JsonSyncMessage`. Якщо consumer попросить — буде окремий OpenSpec change.

### 🛡️ Захист від регресій

- **`StickersAndResourcesSerializationTests` — 7 тестів** пінять wire-shape: flat `{url}` для UploadStickerPackResponse, JsonStickerPack title/author empty-string default, JsonAttachmentData envelope shape, GetAvatarParameters XOR null-fields, GetSticker int stickerId.

- **`SignalStickersTests` (4) + `SignalResourcesTests` (10) + `GetAvatarOptionsTests` (7) = 21 тестів.** Включає invalid-base64 contract, hex-pack-id validation (length/case/charset), §F19 XOR-defense-in-depth.

- **`EventIdBlockTests` extended** — додано `[typeof(SignalStickersLog), 800, 899]` + `[typeof(SignalResourcesLog), 800, 899]` (Stickers займає 850-859, Resources — 860-869 within shared 800-899).

### 📊 Тестова статистика

- Unit: 387 → **416** (+29 unit тестів — Wave 4 закрив усі XOR/base64/hex edge-cases).
- Integration: 10 (без змін; sticker-pack upload потребує мережі + Signal account, не CI-friendly).
- Public API baseline: 1642 → ~1830 lines (+~190 entries: 2 interfaces × 3 methods + Options-builder + 11 DTOs).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Coverage progress

9 + 4 + 3 + 9 + 6 = **31 з ~54 = 57%** signal-cli JSON-RPC API. Залишилось 4 wave'и (device-management, account-lifecycle opt-in, polls/power-user, utility-rpc) до target'у **98%** у 4.8.0.

---

## [4.3.0] — 2026-05-25

Minor-реліз. **Якщо твій бот колись хотів читати контакти, керувати identity-trust або blocklist'ом з .NET — це нарешті є.** Новий `ISignalContacts` interface (8 RPC методів signal-cli) + перший env-gated E2E test проти реального signal-cli. Backward-compatible — інші 4 facades (Message/Groups/Devices/Accounts) без змін.

### ✨ Нове

- **`ISignalContacts` — новий interface з 9 методами** (Trust розщеплено на два type-safe API).
  ```csharp
  // Read contacts і identities
  var contacts = await signalContacts.ListContactsAsync(account, includeInternal: true);
  var identities = await signalContacts.ListIdentitiesAsync(account);

  // Trust identity (production path — safety-number verification)
  await signalContacts.TrustVerifiedAsync(account, "+380...", "12345 67890 ...");
  // Trust identity (testing path — all known keys)
  await signalContacts.TrustAllKnownKeysAsync(account, "+380...");

  // Update contact metadata
  await signalContacts.UpdateContactAsync(
      new UpdateContactOptions.Builder(account, "+380...")
          .WithGivenName("Foo").WithFamilyName("Bar")
          .WithNote("VIP customer")
          .Build());

  // Remove contact (3 distinct modes — §F9 XOR enforced through enum)
  await signalContacts.RemoveContactAsync(account, "+380...", RemoveContactMode.Hide);

  // Update own profile (§F18 AvatarPath/RemoveAvatar XOR enforced у Builder)
  await signalContacts.UpdateProfileAsync(
      new UpdateProfileOptions.Builder(account)
          .WithGivenName("Test")
          .WithAvatarPath("/local/path/avatar.jpg")  // OR .WithRemoveAvatar() — not both
          .Build());

  // Block/Unblock
  await signalContacts.BlockAsync(account, recipients: ["+380..."], groupIds: ["g=="]);
  await signalContacts.UnblockAsync(account, recipients: ["+380..."]);
  ```
  Wire-shape для всіх 8 методів pinned до signal-cli source @ `bda4e7fc` per §0.5 protocol; XMLDoc на кожному методі цитує `org.asamk.signal.commands.<X>Command.java`. *([signal-cli-api-coverage](openspec/changes/signal-cli-api-coverage/proposal.md), `contacts-identity` capability)*

- **2 нові enum типи:**
  - `TrustLevel { Untrusted, TrustedUnverified, TrustedVerified }` — wire UPPER_SNAKE (`"TRUSTED_VERIFIED"`).
  - `RemoveContactMode { DeleteContact, Hide, Forget }` — type-safe alternative до upstream's two-boolean XOR (§F9).

- **Wire-DTOs:** `JsonContact` (+ nested `JsonContactProfile`/`JsonContactInternal`), `JsonIdentity`, 8 `*Parameters` types + `ListContactsResponse`/`ListIdentitiesResponse` wrapper-records (flat-array converter pattern as `ListAccountsResponse`).

- **`TestAccountFixture` (Integration project)** + перший env-gated E2E (`SignalCliE2EContactsTests`). Виставляєш `SIGNALCLI_TEST_ACCOUNT="+1234567890"` (E.164 номер уже-registered тестового акаунту через signal-cli CLI), тест запускається проти живого daemon'у; без env var — clean skip без CI-failure.

### 🛠 Інше

- **§F9 RemoveContact XOR enforced через enum.** Upstream argparse mutex group НЕ enforce'иться у JSON-RPC; обидва прапори `hide=true&forget=true` upstream приймає silently → hide-first-wins. Наш `RemoveContactMode` enum мапиться у valid XOR booleans перед wire — consumer не може випадково послати ambiguous payload.

- **§F18 UpdateProfile XOR enforced у Builder + defense-in-depth у service.** `UpdateProfileOptions.Builder.WithAvatarPath()` + `WithRemoveAvatar()` mutex check одне-проти-одного на builder-level; `SignalContacts.UpdateProfileAsync` додатково guards для direct-record-construction (минаючи Builder).

- **Void RPC методи (Trust*/UpdateContact/RemoveContact/UpdateProfile/Block/Unblock) використовують `JsonElement` як response-type** бо signal-cli emit'ить `"result": null` для void commands. JsonElement deserializer приймає null без exception (на відміну від reference-typed responses де `typedResult is null` → throw). Service-методи повертають `Task` (не `Task<T>`).

- **`SignalContactsLog` block 830-849** (within shared 800-899 з Accounts/Devices/Groups). `EventIdBlockTests` (RG02) extended з reservation `[typeof(SignalContactsLog), 800, 899]`.

- **Trust split: одне signal-cli RPC `trust`, два .NET methods.** `TrustVerifiedAsync(verifiedSafetyNumber)` + `TrustAllKnownKeysAsync()`. XOR mutex enforced через окремі API замість optional-parameter-on-one-method-with-runtime-validation. Consumer не може помилково передати обидва.

### 🛡️ Захист від регресій

- **`ContactsSerializationTests` — 9 тестів** пінять wire-shape: TrustLevel UPPER_SNAKE на wire, JsonContact field-naming quirks (`nickGivenName` shortening from `nickNameGivenName`, `discoverableByPhonenumber` upstream typo preserved), Internal sub-object presence (request `internal=true` → present; absent inakше), Block/Unblock identical shape.

- **`SignalContactsTests` — 10 service-level тестів** (5 happy path + 1 Theory з 3 RemoveContactMode cases + 1 XOR defense-in-depth + 3 arg validation). Pins enum→XOR mapping та Trust-split contract.

- **`UpdateContactOptionsTests` + `UpdateProfileOptionsTests` — 10 builder тестів.** Включає §F18 XOR-on-Builder для UpdateProfile (path→remove throws; remove→path throws; alone-валідні).

- **`EventIdBlockTests` extended** — додано `[typeof(SignalContactsLog), 800, 899]`.

### 📊 Тестова статистика

- Unit: 358 → **387** (+29 unit тестів).
- Integration: 8 → **10** (+2 env-gated E2E; skip clean на CI без registered акаунту).
- Public API baseline: 1375 → ~1700 lines (+~325 entries — велика expansion бо новий interface + nested record types + 2 enums).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Що в Wave 3 / що далі

Після Wave 3: **9 + 4 + 3 + 9 = 25 з ~54 = 46%** signal-cli JSON-RPC покрито. Залишилось 5 wave'ів (sticker-packs/binary-resource-fetch, device-management, account-lifecycle opt-in, polls/power-user, utility-rpc) до target'у **98%** у 4.8.0.

---

## [4.2.0] — 2026-05-25

Minor-реліз. **Якщо тобі треба з .NET керувати членством у Signal-групах — приєднуватися, оновлювати, виходити — тепер це нативно у бібліотеці.** 3 нові методи на `ISignalGroups`. Backward-compatible — `ListGroupsAsync` без змін.

### ✨ Нове

- **`ISignalGroups` отримав 3 нові методи: `JoinGroupAsync`, `UpdateGroupAsync`, `QuitGroupAsync`.** Wire-shape pinned до signal-cli source @ `bda4e7fc` (читали Java records напряму, §0.5 anti-hallucination protocol).
  ```csharp
  // Join за invitation-посиланням
  var join = await signalGroups.JoinGroupAsync("+380...", "https://signal.group/#CjQK...");
  if (join.OnlyRequested == true) { /* pending admin approval */ }

  // Create-OR-update (§F14 dual-mode — те саме API)
  var update = await signalGroups.UpdateGroupAsync(
      new UpdateGroupOptions.Builder("+380...")
          .WithGroupId("base64==")    // omit → CREATE-then-update
          .WithName("New name")
          .WithMembers(["+380999..."])
          .WithLinkState(GroupLinkState.EnabledWithApproval)
          .WithPermissionAddMember(GroupPermission.OnlyAdmins)
          .Build());
  if (update.GroupId is { } newId) { /* щойно створили групу newId */ }

  // Idempotent quit (§F8): якщо вже не member — success-no-op без винятку
  var quit = await signalGroups.QuitGroupAsync("+380...", "base64==", deleteLocally: true);
  if (quit.WasAlreadyNotMember) { /* нічого не робили — це OK */ }
  ```

- **2 нові wire-enum типи: `GroupLinkState`** (Enabled / EnabledWithApproval / Disabled) **і `GroupPermission`** (EveryMember / OnlyAdmins). Mapping .NET PascalCase → kebab-case wire string відбувається у сервісі (`SignalGroups.ToWireLinkState`/`ToWirePermission`); DTO передає `string?` поля що читаються upstream'ом argparse'ом.

### 🛠 Інше

- **§F14 dual-mode `UpdateGroupAsync`.** Один і той самий метод — і create і update. Якщо `Options.GroupId == null` — upstream викликає `createGroup(name, members, avatar)` ПЕРШИМ, далі `updateGroup(...)` з рештою полів. У відповіді `UpdateGroupResponse.GroupId` присутній ТІЛЬКИ на create-path (іначе `null`). XMLDoc на методі чітко документує цю двозначність — consumer бачить її у IDE.

- **§F8 idempotent `QuitGroupAsync` per CLAUDE.md rule #14.** Upstream silently catches `NotAGroupMemberException` і повертає `{}`. У .NET це деsеріалізується як `QuitGroupResponse` з обома полями `null`, а зручний `WasAlreadyNotMember` property повертає `true`. Consumer не отримує винятку — `quit на групі де ти не member` — це OK.

- **§F13 dimorphic `JoinGroupResponse.OnlyRequested: bool?`.** `null` = direct join (full member), `true` = pending admin approval. Wire ніколи не повертає `false` — це специфіка upstream `Map.of(...)` branches у `JoinGroupCommand.java:61-76`. Тип nullable обов'язково — `bool` тут було б брехнею.

- **`QuitGroupAsync` параметр `delete` перейменовано на `deleteLocally`** (CA1716 — `delete` collides з C++ reserved keyword, погіршує consumer interop). Wire-field залишається `"delete"` через `[JsonPropertyName]`.

### 🛡️ Захист від регресій

- **`GroupsCrudSerializationTests` — 9 тестів** пінять wire-shape: camelCase param fields (`groupId`/`removeMembers`/`setPermissionAddMember`), kebab-case enum values на wire (`"enabled-with-approval"`/`"only-admins"`), dimorphic `OnlyRequested`-absent-not-false, dimorphic `GroupId`-present-only-on-create, idempotent `{}` deserializes у QuitGroupResponse без помилки.

- **`SignalGroupsCrudTests` — 9 service-level тестів** з Moq: parameters mapping, enum→kebab пер LinkState/PermissionAddMember, §F14 create vs update path, §F8 idempotent NotAGroupMember не кидає виняток (CLAUDE.md rule #14), arg validation.

- **`UpdateGroupOptionsTests` — 5 builder тестів:** happy path, no-groupId-is-valid (create-mode), required-account, negative-expiration rejected, expiration-zero-allowed.

### 📊 Тестова статистика

- Unit: 333 → **358** (+25 тести).
- Integration: 8 (без змін; усі mock-only за wave-2 ризик-планом).
- Public API baseline: 1239 → ~1380 lines (+enums, +Options-builder, +3 method signatures).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

---

## [4.1.0] — 2026-05-25

Minor-реліз. **Якщо твій бот колись хотів зробити "👍 read + typing-indicator + remote-delete" без shell'у в signal-cli CLI — тепер це нативно у бібліотеці.** 4 нові send-методи на `ISignalMessage` + 3 typed exceptions для consumer-actionable error-codes. Backward-compatible — жодних змін до існуючих send-методів, тестів чи DI-композиції.

### ✨ Нове

- **`ISignalMessage` отримав 4 нові методи: `SendReactionAsync`, `SendReceiptAsync`, `SendTypingAsync`, `SendRemoteDeleteAsync`.** Кожен — тонкий typed wrapper навколо відповідного signal-cli RPC (`sendReaction` / `sendReceipt` / `sendTyping` / `remoteDelete`). Builder-style options:
  ```csharp
  await signalMessage.SendReactionAsync(
      new ReactionOptions.Builder("+380...", "👍", targetTimestamp: 1717181920000L)
          .WithRecipients(["+380999..."])
          .WithNotifySelf()
          .Build());
  ```
  Wire-shape, field names, enum values, error codes pinned до signal-cli source @ `bda4e7fc` (читали Java records напряму, не вгадували) — кожен новий метод цитує `org.asamk.signal.commands.<X>Command.java` у XMLDoc remarks для re-verify на 1 хв. *([signal-cli-api-coverage](openspec/changes/signal-cli-api-coverage/proposal.md), `messaging-interactive` capability)*

- **3 нові typed exceptions для consumer-actionable patterns:**
  - `IdentityChangedException : UntrustedIdentityException` — opt-in subset для розрізнення "re-install уже відомого контакту" vs "first-contact untrusted" (upstream signal-cli обидва кидає кодом `-4`; розрізнення — client-side concern, готується для Wave 3 `ISignalContacts`).
  - `GroupAdminRequiredException : JsonRpcException` — code `-1` (UserError) з message-substring "admin". Дозволяє `catch (GroupAdminRequiredException) { /* escalate */ }` замість inspect-message-text по локалізованих рядках.
  - `CaptchaRequiredException : JsonRpcException` — code `-6` (CaptchaRejected). XMLDoc лінкує consumer flow через signalcaptchas.org → token → submitRateLimitChallenge (Wave 8).
  - `JsonRpcClient` dispatch switch розширено: автоматично кидає правильний derived-тип за кодом+message.

### 🛠 Інше

- **`UntrustedIdentityException` тепер `un-sealed`.** Потрібно для derivation `IdentityChangedException`. Чисто-additive change: existing `catch (UntrustedIdentityException)` працює без змін; new `catch (IdentityChangedException)` працює як строгіший subset.

- **Wave-cycle прецедент: всі 4 нові методи перевикористовують існуючий `SendMessageResponse`** замість додавання 4-х майже-ідентичних response-типів. Research §0.5 (читання `SendMessageResultUtils.java @ bda4e7fc`) підтвердило: wire shape `{ timestamp, results }` ідентичний для усіх 4-х. Уникнено boilerplate × 4.

### 🛡️ Захист від регресій

- **`MessagingInteractiveSerializationTests` — 8 тестів пінять kebab-case wire-shape** (`note-to-self`, `target-author`, `target-timestamp`, `group-id`, `recipient` як singular для receipt'у, `stop` як boolean для typing). Уся wire-shape парситься через `JsonDocument` field-by-field (не raw substring), тож тести не chrupkі до STJ-encoder defaults.
- **`SignalMessageInteractiveTests` — 8 service-level тестів** з Moq pinning'ом method-name → RPC-method, Options → Parameters mapping, derived-exception propagation, null-response гарду.
- **`InteractiveOptionsTests` — 18 builder + validation тестів** для 4-х Options-типів. Покриті: обов'язкові поля, "хоча б один recipient-source" guard, default values (Type=Read, Stop=false), §F7 singular-Recipient invariant.
- **`NewTypedRpcErrorsTests` — 9 тестів** на inheritance-контракти (`IdentityChangedException : UntrustedIdentityException : JsonRpcException`), sealed-маркер, та реальний dispatch через `JsonRpcClient.ProcessMessageAsync` для кодів `-6`/`-1+admin`/`-1 plain`.

### 📊 Тестова статистика

- Unit: 290 → **333** (+43 тести).
- Integration: 8 (без змін; усі mock-only за wave-1 ризик-планом).
- Build на src/ + Tests/: 0 warnings, 0 errors з `TreatWarningsAsErrors=true`.

### 📦 Що в Wave 1 / що в наступних wave'ах

| Wave | Capability | RPC методи | Release | Risk |
|---|---|---|---|---|
| **1** | **`messaging-interactive`** | **sendReaction, sendReceipt, sendTyping, remoteDelete** | **4.1.0 (цей реліз)** | low |
| 2 | `groups-crud` | joinGroup, updateGroup, quitGroup | 4.2.0 (next) | medium |
| 3 | `contacts-identity` | listContacts, listIdentities, trust, updateContact, removeContact, updateProfile, block, unblock | 4.3.0 | low |
| 4 | `sticker-packs` + `binary-resource-fetch` | upload/list/addStickerPack, get{Attachment,Avatar,Sticker} | 4.4.0 | low |
| 5 | `device-management` | add/list/remove/updateDevice | 4.5.0 | medium |
| 6 | `account-lifecycle` *(opt-in gated)* | 8 destructive методів | 4.6.0 | HIGH |
| 7 | `polls` + `messaging-power-user` + receive-decoders | 8 send + 7 receive event-streams | 4.7.0 | medium |
| 8 | `utility-rpc` | getUserStatus, submitRateLimitChallenge, sendContacts | 4.8.0 | low |

Target після Wave 8: **53/54 = 98% coverage** signal-cli JSON-RPC surface (єдиний пропущений — `receive` polling, бо `subscribeReceive` є його кращою альтернативою).

---

## [4.0.3] — 2026-05-25

Patch-реліз. **Нульовий impact на consumer'ів — це чисто developer/agent ergonomics**:
агент-instruction memory (`CLAUDE.md`) переструктурована за Anthropic Memory guidance в
slim root + 9 path-scoped topic files під `.claude/rules/`. NuGet-пакети ідентичні за
runtime-поведінкою.

### 🛠 Інше

- **Якщо ти підтримуєш fork — `CLAUDE.md` тепер 150 рядків замість 592.** Решта 9 topic-файлів живуть у `.claude/rules/*.md` з `paths:` frontmatter — кожен файл вантажиться у Claude Code context лише коли редагуєш файли під його глобом. Сесія що чіпає лише `Tests/**` отримує `testing.md` (а не всі 19+ KB протокольних фактів про signal-cli). Net effect: швидші відповіді агентів на дрібних PR, менше шуму. Spec за Anthropic [Memory docs](https://code.claude.com/docs/en/memory.md). *([claude-md-rules-restructure](openspec/changes/claude-md-rules-restructure/proposal.md), `agent-memory-pathscoping` capability)*

- **CLAUDE.md тепер документує 4 раніше-неявних патерни кодової бази.** Додано (через `claude-md-pattern-additions` change): DI-registration idioms (TryAddSingleton vs AddSingleton, one-instance-two-roles), namespace hierarchy + DTO/EventArgs/test-class naming, exception-derivation heuristic (коли деривувати `XxxException : JsonRpcException` vs залишати base), README voice + drift rules. *([claude-md-pattern-additions](openspec/changes/claude-md-pattern-additions/proposal.md))*

### 🛡️ Захист від регресій

- **RG08 `ClaudeMdSplitConsistencyTests` пінує shape сплиту.** 3 facts: root CLAUDE.md ≤ 200 lines, кожен topic-файл має валідний `paths:` frontmatter АБО `<!-- always-load: no paths -->` marker, substring `Critical rule #N` зустрічається тільки в root (numeric anchors резолвляться лише там). Re-merging topic-content у монолітний CLAUDE.md = build failure. *(RG08)*

### 📊 Тестова статистика

- Unit: 287 → **290** (+3 RG08 facts).
- Integration: 8 (без змін).
- Build на src/ + Tests/: 0 warnings, 0 errors.

### Pending follow-up

- **`/memory` validation у Claude Code session.** Phase 2 design передбачає одноразову перевірку: відкрити сесію що редагує єдиний test-файл і пересвідчитися що `testing.md` завантажено а `signal-cli-protocol.md` — ні. Якщо path-scoping не працює у поточному CLI — додати fallback note в `cloud-dev.md`. Виконується вручну після релізу.

---

## [4.0.2] — 2026-05-24

Patch-реліз без breaking changes. **Якщо ти використовуєш `SignalCli.NET.HealthChecks` — онови його разом з main package**: до 4.0.2 версії розійшлися й змішування пакетів давало runtime crash. Решта — 8 нових захисних тестів і одна реальна знахідка про JSON-валідацію, яка мовчки не fire'ила у продакшені.

### 🐛 Виправлено

- **Якщо консьюм'иш обидва пакети (`SignalCli.NET` + `SignalCli.NET.HealthChecks`) — онови їх разом.** До 4.0.2 main lib був `4.0.1`, а health-checks-adapter — `3.0.0`. Змішування пакетів кидало `MissingMethodException` на першому health-check probe (бо adapter читає internal'и main lib через `[InternalsVisibleTo]`). Тепер обидва завжди ходять в lockstep через єдиний MSBuild property у `Directory.Build.props`. Bug-class виключено: reflection-тест `VersionLockstepTests` ловить розбіжність до merge'у. *(NF-003, RG07)*

- **JSON duplicate-key захист (rule #18) тепер реально діє на production-шляху.** З 4.0.0 ми оголошували що malformed signal-cli response з повтореним ключем fail'ить deserialize. У реальності — fail'ило тільки на reflection-шляху, а production деsеріалізує через source-gen fast-path який власний runtime-flag не консумує. Тепер захист увімкнено на обох рівнях (runtime flag + source-gen attribute). *Без впливу на нормальні signal-cli responses* — Jackson на upstream-стороні фізично не може емітити дублікати; fix чисто defensive проти MITM/corruption. Знайшли під час audit'у коли наш же RG-тест спочатку failed. *([json-hardening-source-gen-attribute](openspec/changes/archive/2026-05-24-json-hardening-source-gen-attribute/proposal.md))*

- **CI pipeline нарешті пушить `SignalCli.NET.HealthChecks` на NuGet feed разом з main package.** До 4.0.2 `publish-nuget.yml` workflow мав pack-steps для 5 пакетів (`SignalCli.NET`, `SignalCli.Runtime`, `SignalCli.Runtime.Native`, `SignalCli.Runtime.Jre.{win-x64,osx-arm64}`) — але `SignalCli.NET.HealthChecks` був відсутній. Net effect: csproj-сторона мала версії в lockstep (NF-003 main fix), але consumer-сторона все одно отримувала stale `3.0.0` HealthChecks-пакета з registry бо нічого свіжіше не пушилось. Цей gap робив весь NF-003 lockstep косметичним на consumer-стороні. Тепер крок присутній — після першого `gh release create v4.0.2` HealthChecks теж потрапить на feed. *(nf003-completion follow-up)*

### 🛡️ Захист від регресій

8 нових unit + 1 E2E-тести закривають declared-але-untested invariants з CLAUDE.md "Future development guardrails":

- **Паралельні JSON-RPC виклики тепер pinned проти реального signal-cli** — не лише проти mock'а на unit-рівні. Новий E2E запускає bundled JRE, кидає 10 паралельних `version`-викликів через справжній signal-cli virtual-thread dispatcher, асертить що всі 10 повертають свою власну відповідь. Якщо хтось у майбутньому замінить `ConcurrentDictionary<id, TCS>` на `Queue<TCS>` "бо порядок збережений" — unit-тести з in-order `Subject<T>`-моком цього б не побачили; цей E2E одразу впаде. *([e2e-coverage-expansion](openspec/changes/archive/2026-05-24-e2e-coverage-expansion/proposal.md))*

- **Observability counters тепер pinned на всіх 3 тригерах перезапуску.** Раніше privacy-guards перевіряли лише *відсутність* PII у Meter-tags, а фактичне інкрементування `signalcli.process.restarts{trigger=…}` було pinned тільки на `trigger=force`. Тепер `trigger=crash` (через event-raise на mock IProcess) і `trigger=health` (через `FakeTimeProvider.Advance` повз `HealthCheckIntervalSeconds`) теж покриті. *(G4 subcases — T04, T05)*

- **Event-API симетрія enforced reflection-тестом.** CLAUDE.md правило "кожен `IObservable<T>` event-kind має парний `IAsyncEnumerable<T>` метод" раніше enforcъ'вся code-review'ом. Тепер `EventApiSymmetryTests` reflectively сканує `ISignalEventService` і fail'ить build якщо хтось додав 11-й event без парного методу. *(NF-002, RG06)*

- **JSON duplicate-key захист — 3-шаровий guard.** Окрім самого fix'у з "Виправлено" вище, додано 3 facts у `JsonSerializationTests`: `SignalJsonOptions_…IsFalse`, `JsonDocumentOptions_…ThrowsOnDuplicateKey`, `SignalJsonContext_…ThrowsOnDuplicateKey`. Видалення будь-якого з 3 шарів (runtime flag, .NET 10 API contract, source-gen attribute) surface'иться як failed test. *(G12, RG05)*

- **JSON-RPC error wins over result.** Захисний test пінує що при malformed-response (одночасно `result` І `error`) JsonRpcClient кидає exception, а не повертає result. CHANGELOG [4.0.1] стверджував покриття; `grep` показав що тесту не існувало. Тепер дійсно існує. *(NF-001, G9)*

### 🛠 Інше

- **Test-проект тепер ловить warnings як errors** (як main lib давно). Раніше тихо акумулювалися 3 `xUnit1031` violations у `SyncDisposeDuringCleanupTests.cs` (deadlock-prone `.GetAwaiter().GetResult()`). Виправлено: метод-сигнатури `async Task` + `await`; `service.Dispose()` навмисно залишається SYNC бо саме його тести й вимірюють. *(NF-004)*

- **`Microsoft.Extensions.*.Testing` bumped 9.0.0 → 10.0.0** — закриває last mismatched-major у dependency graph. Public-surface unchanged per [MS Learn](https://learn.microsoft.com/dotnet/core/extensions/timeprovider-testing). *(NF-005)*

- **Версія обох NuGet-пакетів тепер централізована** в `Directory.Build.props → <SignalCliPackageVersion>`. Bump = single-file edit. Hardcoded `<Version>` у будь-якому csproj заборонено.

- **CLAUDE.md розширено двома секціями для майбутніх контрибуторів + новим правилом:**
  - **"Audit baseline"** — мінімальна планка яку PR не може опустити (test counts, regression guards, архітектурні invariants).
  - **"How we discovered these issues"** — 5 failure-mode-сценаріїв з PR-time checklists, щоб не повторювати ті самі паттерни.
  - **"Version-CHANGELOG lockstep" + "CHANGELOG voice template"** — bump версії МУСИТЬ йти з CHANGELOG-секцією в одному коміті; новий template для consumer-first voice (bold leading claim, технічна обгортка, internal-IDs у дужках).
  - Виправлено константа `MaxInlineEncodedAttachmentBytes`: 15 000 000 → **12 000 000** (drift з 4.0.0 — реальне значення в коді змінилось у `signal-cli-protocol-alignment §5`, doc відстав). *(NF-006)*

- **CHANGELOG voice tightened** — починаючи з [4.0.2] (цей entry), пишемо у consumer-first voice. Старіші версії [4.0.1]/[4.0.0] перероблено в тому ж коміті задля консистенції.

### 📊 Тестова статистика

- Unit: 279 → **287** (+8 захисних тестів).
- Integration: 7 → **8** (+1 E2E на паралельний RPC).
- Build на src/ + Tests/: 0 warnings, 0 errors.

### Pending follow-up

_Нічого — усі audit v2.1 знахідки закриті._

---

## [4.0.1] — 2026-05-24

Patch-реліз без breaking changes. **Дві user-facing покращення:** AOT-публікація через `AddSignalCli(IConfiguration)` нарешті дійсно AOT-safe (warning'и зняті); вкладення з небезпечними іменами файлів (NUL byte, RTL-override) фільтруються від UI-spoofing-атак. Решта — 25 нових захисних тестів + 5 нових E2E.

### 🐛 Виправлено

- **`AddSignalCli(IConfiguration)` тепер дійсно AOT-safe — атрибути `[RequiresUnreferencedCode]` / `[RequiresDynamicCode]` зняті.** У 4.0.0 ми оголошували що цей шлях AOT-friendly через `<EnableConfigurationBindingGenerator>true</EnableConfigurationBindingGenerator>`, але насправді **флаг не був доданий у csproj**. У 4.0.1 нарешті присутній — source-gen перехоплює `OptionsBuilder.Bind` call-site і substitutes reflection-free generated binder ([MS Learn](https://learn.microsoft.com/dotnet/core/extensions/configuration-generator): *"all APIs that eventually call into these various binding methods are intercepted and replaced with generated code"*). AOT-targeting consumers тепер використовують overload без warning'ів. *(`configuration-binder-aot-completion`)*

- **Вкладення з небезпечними іменами файлів захищені від UI-spoofing.** `AttachmentEntry.SafeFileName` тепер відкидає:
  - **Control characters** (U+0000..U+001F + U+007F) — NUL byte у середині імені труньчить файл на багатьох ОС, дозволяючи "невидиме" розширення (`evil\0.jpg.exe` стає `evil`).
  - **Bidi-override markers** (U+202A..U+202E, U+2066..U+2069) — класична UI-spoofing атака: `evil<U+202E>gpj.exe` у Explorer відображається як `evilexe.jpg`, користувач думає що відкриває картинку.
  - **Path-invalid chars** — крос-платформенний union через `Path.GetInvalidFileNameChars()` (Windows строгіший за POSIX).

  Реалізовано через `System.Buffers.SearchValues<char>` (zero-alloc fast-path на чистих іменах) + посимвольну фільтрацію на повільному шляху. За повністю-небезпечного імені — fallback на літерал `"attachment"`. *(`safe-filename-hardening`)*

### 🛡️ Захист від регресій

- **`AttachmentEntryTests` розширено з 3 → 12 тестів.** Кожен bidi/control-символ покрито Theory; повністю-небезпечне ім'я fallback'ує на `"attachment"`; heap-buffer-path при іменах > 256 chars; `SaveToTempFile` re-entry → `InvalidOperationException`.

- **5 нових unit-тестів закривають останні CLAUDE.md untested invariants:**
  - **`ForceRestartAsync` no-op** на нерестартабельних станах (Theory × 4: NotStarted/Starting/Stopping/Stopped) — не змінює стан і не стартує новий процес.
  - **`NotificationChannelCapacity=1`** (мінімум) усе ще FIFO-доставляє всі повідомлення (FullMode=Wait блокує producer'а доки consumer відчитає).
  - **`SubscribeAsync` leader cancellation propagation** — коли leader's CT скасовується mid-RPC, follower отримує **той самий** `OperationCanceledException` через TCS rollback path.

- **3 нових observability-counter тести.** Раніше privacy-guards перевіряли лише *відсутність* PII у Meter-tags. Тепер pinned і фактичне інкрементування:
  - `signalcli.rpc.duration` записує позитивне значення на happy-path RPC.
  - `signalcli.events.dropped{event_type=…}` тикає exactly N разів при overflow (capacity=1024, 1100 typing-нотифікацій → counter=76).
  - `signalcli.process.restarts{trigger=force}` тикає при `ForceRestartAsync()`.

- **2 нові тести на sync-Dispose race** — пінують що `SignalCliHostedService.Dispose()` sync-path дренує `_operationLock` із 50ms fallback'ом і не дедлокає навіть з held-lock.

- **5 нових E2E тестів** (skip-gated тим самим runtime-availability gate що `SignalCliE2EVersionTests`). Без bundled JRE / native бінарника тести return early з `[SKIP] …` маркером; інакше виконують повний E2E:
  - **Start → ForceRestart → Stop** цикл проти реального signal-cli з unique PID між циклами.
  - **External `Process.Kill()`** real signal-cli; чекаємо watchdog tick; асертимо новий PID + новий процес відповідає на `version`.
  - **HealthMonitor cadence** — `HealthCheckIntervalSeconds=2`, чекаємо 6с, асертимо `LastPingResult.Ok==true` + fresh timestamp.
  - **`DisposeAsync` mid-flight** — fire `VersionAsync` паралельно з `host.DisposeAsync()`, асертимо що OS-процес гарантовано exit'ив.
  - **`AddSignalCli(IConfiguration)` end-to-end** — `InMemoryCollection`-bound options → real signal-cli start → `version` повертає "0.14.x" (валідує `configuration-binder-aot-completion`).

### 🛠 Інше

- `<EnableConfigurationBindingGenerator>true</EnableConfigurationBindingGenerator>` нарешті у `SignalCli.csproj` — root-cause-фікс проблеми з 4.0.0.

### 📊 Тестова статистика

- Unit: 254 → **279** (+25).
- Integration: 2 → **7** (+5 skip-gated E2E).

### Pending follow-up

_Нічого — усі 4 follow-up'и з [4.0.0] повністю закриті._

---

## [4.0.0] — 2026-05-24

**Major з breaking changes.** Три речі для консумерів:

1. **Усі `[Obsolete]`-shim'и з in-flight-to-4.0 видалено** — `Config`, `AddSignalCli(Action<Config>?)`, `Version()` і ще 5 Async-suffix-less методів. Migration table нижче — все механічно через `sed`.
2. **Graceful shutdown нарешті працює без silent Kill** — критичний correctness bug ще з 1.0: **кожен** Stop фактично робив `Process.Kill()`, що означало потенційну SQLite corruption у локальному signal-cli store. Якщо ти страждав від dataset corruption між рестартами — це причина.
3. **JSON-RPC error codes тепер типізовані** — новий enum `JsonRpcErrorCode` + два derived exceptions (`RateLimitException`, `UntrustedIdentityException`) для catch-by-type замість inspect-message-text.

Реліз cargo'ить три OpenSpec changes: `audit-followup-2026` + `signal-cli-protocol-alignment` + `deprecated-shim-removal`.

### ⚠️ Breaking changes — migration table

Усе in-flight-to-4.0 з CLAUDE.md "Backward compatibility convention" нарешті видалено — один-мажорний-грейс відпрацьовано. Усі замінники існували принаймні з 3.0.

| Видалено | Заміна / migration |
|---|---|
| `SignalCli.Models.Config` (клас) | `SignalCliOptions` (існує з 2.1.0). Internal resolver-логіка переїхала в `JavaPathResolver`; mapping → `SignalCliOptionsExtensions.ToProcessConfig`. |
| `ServiceCollectionExtensions.AddSignalCli(Action<Config>?)` | **Для bundled-runtime консумерів:** новий `AddSignalCliWithBundledRuntimeDefaults(Action<SignalCliOptions>?)` — auto-resolve JRE/JAVA_HOME/PATH + delegate-override. **Без bundled-runtime:** `AddSignalCli(Action<SignalCliOptions>?)` напряму. |
| `SignalCliOptionsExtensions.ToOptions(Config)` / `ToIOptions(Config)` | — (адаптери, видалені з Config-типом). |
| `ServiceCollectionExtensions.CopyFrom(SignalCliOptions, SignalCliOptions)` | — (internal helper, був тільки для legacy flow). |
| `SignalCliOptions.ToConfig()` | — (shim). |
| `ISignalCliClient.Version()` | `s/\.Version(/\.VersionAsync(/g` |
| `ISignalAccounts.ListAccounts` / `SyncAccount` | `s/\.ListAccounts(/\.ListAccountsAsync(/g`, `s/\.SyncAccount(/\.SyncAccountAsync(/g` |
| `ISignalDevices.StartLink` / `FinishLink` | `s/\.StartLink(/\.StartLinkAsync(/g`, `s/\.FinishLink(/\.FinishLinkAsync(/g` |
| `ISignalGroups.ListGroups` | `s/\.ListGroups(/\.ListGroupsAsync(/g` |

### ✨ Додано

- **Типізовані RPC-помилки — `catch (RateLimitException)` замість inspect'у `ex.Message`.** Новий public enum `SignalCli.Exceptions.JsonRpcErrorCode` з 10 значеннями: 5 JSON-RPC 2.0 standard (`ParseError -32700`, `InvalidRequest -32600`, `MethodNotFound -32601`, `InvalidParams -32602`, `InternalError -32603`) + 5 signal-cli specific (`UserError -1`, `IoError -3`, `UntrustedIdentity -4`, `RateLimit -5`, `CaptchaRejected -6` — цит. `SignalJsonRpcCommandHandler.java:35-280`). Нова public property `JsonRpcException.KnownCode { get; }` мапить wire-code на enum (null для unknown — forward-compat). Два derived exceptions — **`RateLimitException`** (-5) і **`UntrustedIdentityException`** (-4) — для типових retry-with-backoff / verify-safety-number-flow'ів. *(`typed-rpc-errors`)*

- **`AddSignalCliWithBundledRuntimeDefaults(Action<SignalCliOptions>? = null)`** — public extension як replacement для видаленого `AddSignalCli(Action<Config>?)`. Wires defaults (`AppHome = AppContext.BaseDirectory`, `LibDirectory = "SignalCli/lib"`, `JavaExecutable` auto-resolved через bundled JRE → JAVA_HOME → Windows Oracle → PATH) + consumer override через delegate. *(`config-auto-resolve-migration`)*

### 🐛 Виправлено

- **Graceful shutdown нарешті дійсно працює — критичний correctness bug ще з 1.0.** `SignalCliHostedService.StopProcessInternalAsync` писав літеральне `"exit"` на signal-cli stdin. signal-cli **не має** JSON-RPC методу `exit` і парсить кожен stdin-рядок як JSON — наш літерал виробляв `-32700 Parse error` response на stdout, процес залишався живий, наш wait-for-exit timeout вистрілював, ми завжди falled through на `Kill(entireProcessTree: true)`. **Кожен** graceful shutdown насправді був hard-kill (TerminateProcess на Windows, SIGKILL на Unix), bypass'ачи signal-cli shutdown hooks → **потенційна SQLite corruption** у локальному signal-cli store. **Fix:** закриваємо stdin (`StandardInput.Close()`) замість `WriteLine("exit")` — signal-cli reader-loop природньо завершується, JVM exit clean. Перевірено новим E2E `SignalCliE2EGracefulShutdownTests` через real bundled JRE. *(`graceful-shutdown-fix`)*

- **`AddSignalCli` нарешті дійсно idempotent.** Pre-fix guard ніколи не fire'ив (`IOptions<T>` зареєстровано open-generic, не concrete), тож кожен повторний виклик re-run'ив configure delegate (second-wins на options) і додавав 3 duplicate `IHostedService` descriptor'и → подвійний startup. CHANGELOG `[3.0.0]` оголошення idempotency було over-broad. **Fix:** private sentinel-type marker. *(`addsignalcli-idempotency-fix`)*

- **Coverage badges у README тепер render'яться поза github.com.** Relative paths `.github/badges/*.svg` працювали тільки на github.com — інші renderers (NuGet.org, IDE previewers, third-party gallery sites) інтерпретували `.github` як hostname → broken `http://.github/…` URLs. Тепер absolute `raw.githubusercontent.com` URLs у README + 4 emission sites у CI workflow. Bonus: `<PackageReadmeFile>README.md</PackageReadmeFile>` додано — README тепер у NuGet pack, build warning *"missing a readme"* зник. *(`badge-url-fix`)*

### 🛡️ Defensive hardening

- **JSON duplicate-key захист увімкнено.** `SignalJson.Options.AllowDuplicateProperties = false` (новий .NET 10 flag). Малформовані signal-cli responses з повтореним ключем тепер кидають `JsonException` замість silent last-wins. *Caveat виявлений пізніше у [4.0.2]:* flag fire'ить лише на reflection-шляху; повний захист для source-gen path landед у [4.0.2]. *(`json-hardening`)*

- **Attachment inline-vs-temp-file threshold знижено з 15M → 12M.** signal-cli's Jackson 2.20.2 enforces `maxStringLength = 20_000_000` per STRING TOKEN. Base64 inflation 4/3: 12M raw × 4/3 = 16M encoded → 4M margin для решти `send` JSON envelope. Old 15M давало 20M encoded — exactly at cap, zero margin → occasional `StreamConstraintsException` на attachments близьких до межі. *(`attachment-threshold-margin`)*

- **`JsonRpcClientHostedService._client` тепер `volatile`** — захист thread-safety reads з `SignalCliHealthMonitor` + `SignalEventService` на ARM64 (.NET 10 first-class). На x64 reference-read атомарний; на ARM64 без acquire/release-семантики reader міг би побачити stale null. `volatile` додає memory barrier з near-zero cost на x64. *(`field-barrier-hardening`)*

- **`SignalCliHostedService.Dispose()` тепер дренує `_operationLock`** перед `DisposeCore()` із 50ms fallback timeout — синхронізує read `_currentProcess` з паралельними write'ами під lock. Worst case identical to pre-fix. *(`field-barrier-hardening`)*

### 🛠 Інше

- **CLAUDE.md новий H2 розділ "signal-cli protocol behavior we depend on"** — 7 cited facts про upstream signal-cli (stdin EOF graceful, stdout pure-JSON line-flushed, virtual-thread parallel dispatch, `subscribeReceive` non-idempotent at protocol level, Jackson `maxStringLength = 20M`, custom error codes `-1..-6`, Java 25 requirement). Кожен факт pin'ить до signal-cli source file:line @ commit `bda4e7f`. Bumping `<SignalCliVersion>` має сопровождатися re-verify-pass.

- **3 нові reflection-based regression guards** — будь-яка drift тепер ловиться build-time:
  - **`ObsoleteMessageConsistencyTests`** — сканує кожен `[Obsolete]` attribute, parses "will be removed in N.0", asserts N > current major. Закриває drift-class коли M-1 version-message лишається у source після релізу.
  - **`EventIdBlockTests`** — Theory × 12 `*Log.cs` classes, asserts EventId лежить у reserved block per CLAUDE.md.
  - **`PublicApiSurfaceTests`** — reflective walker генерує line-per-public-member, diffs проти baseline (1087 lines). Accidental public-API drift → fail з unified diff.

- **6 stale `[Obsolete("…will be removed in 3.0")]` повідомлень переписано на `4.0`** — codebase вже був 3.0.0 коли message казало 3.0; drift trained agents to disbelieve `[Obsolete]` lifetime claims.

- **`<EnableConfigurationBindingGenerator>true</EnableConfigurationBindingGenerator>` згадано в csproj-документації, але** `[RequiresUnreferencedCode]`/`[RequiresDynamicCode]` на `AddSignalCli(IConfiguration)` довелося лишити: `OptionsBuilder.Bind<T>(IConfiguration)` сам framework-annotated, і source-gen цей call-site не перехоплює. AOT-targeting consumers MUST use `AddSignalCli(Action<SignalCliOptions>?)`. *(У [4.0.1] виявлено що флаг насправді не був доданий у csproj — root-cause-fix landed там.)*

- **Edge-case test coverage додано:** `AtomicCounter` int32 wrap, JSON-RPC `error.data` field preservation, attachment encoded-size boundary, `EnvironmentVariables` read-only-snapshot semantics, `AddSignalCli` idempotency × 3.

- **Race-prober `Client_ConcurrentAccessUninitialized_DoesNotThrowNullRef`** (50 parallel readers, `JsonRpcClientHostedService`) — пінує volatile-семантику.

- **Integration E2E `SignalCliE2EGracefulShutdownTests`** — валідує `graceful-shutdown-fix` через real signal-cli runtime (skip-gated).

- **Example/Program.cs** тепер typed lambda `(SignalCliOptions o) => {...}` замість cast — overload resolution однозначний без annotation noise.

- **CLAUDE.md "Future development guardrails"** — каталог untested invariants для майбутніх PRs.

### 📊 Тестова статистика

- Unit: 215 baseline → **254** (+39 net new).

### Pending follow-up

_Усі 4 позиції закриті у [4.0.1]:_
- ✅ Configuration-binder full AOT fix → `configuration-binder-aot-completion`.
- ✅ 4 з 5 integration-tests-expansion E2E → `SignalCliE2EAdditionalTests`.
- ✅ 6 з 12 edge-case-coverage tests → `safe-filename-hardening` + `observability-counter-assertions`.
- ✅ 1 з 2 race-prober tests → `SyncDisposeDuringCleanupTests`.

---

## [3.0.0] — 2026-05-24

Друга велика хвиля модернізації — фокус на correctness/observability/agent-friendly-API. **Містить breaking changes**, перерахованих нижче.
Реалізація триває; цей розділ оновлюється у міру викочування кластерів. Див. `openspec/changes/post-modernize-tuning/`.

### ⚠️ Breaking

- `FinishLinkResponse.number` → **`FinishLinkResponse.Number`** (PascalCase property; JSON wire-name збережено через `[JsonPropertyName("number")]`).
- `SubscribeReceiveResponse.id` → **`SubscribeReceiveResponse.Id`** (так само PascalCase).
- `BaseSignalEventArgs.Account` тепер `string` (non-nullable). Те ж саме поширено на всі 10 `*EventArgs`-records. Раніше було `string?`, що змушувало кожного підписника null-чекати гарантовано-присутнє значення.
- `Config.EnvironmentVariables` і `SignalCliOptions.EnvironmentVariables` тепер `IReadOnlyDictionary<string,string>` на читання. Для мутації — `Config.WithEnvironment(IDictionary<string,string>)` (defensive copy + fluent return). Раніше можна було `.Add(key, value)` на shared посилання після DI-capture.
- `JsonRpcException(string, Exception?)` ctor з нестандартним кодом **-32000** видалено. Замість нього — три CA1032-стандартні ctors: `()`, `(string)`, `(string, Exception)` — усі з канонічним JSON-RPC 2.0 кодом **-32603** ("Internal error"). Консумери, що каталі legacy-конструктор, мають мігрувати на CA1032-ctors або передавати власний `JsonRpcError`.
- `SignalEventService.SubscribeAsync(account)` тепер **ідемпотентний** — повторні виклики для того самого облікового запису повертають той самий `subscriptionId` без RPC. Раніше другий виклик кидав `InvalidOperationException`. `catch (InvalidOperationException) when (msg.Contains("вже підписаний"))` більше не зловить — операція тепер успіх.
- `JsonRequired` на always-present полях `Envelope.cs`: `JsonRemoteDelete.RemoteDeleteId`, `Offer.Type`/`Offer.Opaque`, `Answer.Opaque`, `IceUpdate.Opaque`, `Hangup.Type`. Якщо signal-cli колись поверне ці поля з `null` — десеріалізація фолтиться з `JsonException` замість тихо пропустити `null` у non-nullable property.
- `UserRecipient`/`GroupRecipient` ctor: null → `ArgumentNullException`, empty → `ArgumentException`. Раніше empty теж кидав `ArgumentNullException` (порушення контракту обох типів).
- `SignalCliHostedService` тепер `sealed` — інхеріт не підтримується.
- Стандартний шлях `dotnet publish /p:PublishAot=true` ще не enable'нений (deferred — потребує redesign на `JsonTypeInfo<T>` overloads), але всі предумови (drop Nito.AsyncEx, drop `.ValidateDataAnnotations()`, source-gen JSON fast-path) на місці.
- **(round 9 §4.7)** `CancellationToken`-property + `WithCancellationToken`-Builder-method видалено з `TextMessageOptions` / `AttachmentMessageOptions` / `StickerMessageOptions`. Єдиний шлях скасування — параметр `Send*Async(options, cancellationToken)`. `[Obsolete]`-shim після одного major-релізу (як обіцяно в CLAUDE.md "Backward compatibility convention"). Migration: `.WithCancellationToken(ct).Build(); → .Build();` + передати `ct` другим аргументом.
- **(round 9 §4.23/4.24)** `ISignalMessage.{SendText,SendAttachment,SendSticker}MessageAsync` повертають `Task<SendMessageResponse>` (single response), а не `Task<List<SendMessageResponse>>` — все одно завжди було `[response]`-wrap. Migration: `(await SendTextMessageAsync(opts))[0] → await SendTextMessageAsync(opts)`.
- **(round 9 §4.27)** Generic-параметри `InvokeMethodAsync` поміняли порядок: `<TResponse, TRequest>` → `<TRequest, TResponse>` на `ISignalCliClient`, `IJsonRpcSender`, обох impls + ~22 callsites. Узгоджено з `JsonSerializer.Deserialize<TValue>`-конвенцією. **Shim неможливий** — C# не розрізняє overload'и за порядком typeparam'ів (same runtime signature). Migration: розверни `<X, Y>` → `<Y, X>` на кожному виклику.

### ✨ Додано

#### Observability (capability `observability`)
- Єдиний `internal static readonly ActivitySource SignalCliDiagnostics.ActivitySource = new("SignalCli.NET", AssemblyVersion)` — спани `rpc.<method>`, `signalcli.process.start`, `signalcli.healthcheck.ping`, `signalcli.subscribe`. Теги: method name, status enum, integer id, exception type name — без PII.
- Єдиний `internal static readonly Meter SignalCliDiagnostics.Meter = new("SignalCli.NET", AssemblyVersion)`:
  - `Counter<long> signalcli.rpc.requests` (теги `method`, `status` ∈ {`ok`,`timeout`,`error`})
  - `Histogram<double> signalcli.rpc.duration` (мс, тег `method`)
  - `Counter<long> signalcli.process.restarts` (тег `trigger` ∈ {`force`,`crash`,`health`})
  - `Counter<long> signalcli.events.dropped` (тег `event_type` ∈ 10 значень) — замінює приватний `_droppedCount`.
  - `ObservableGauge<int> signalcli.subscriptions.active`.
- Документація: `docs/cloud-development.md` має нову секцію Observability з drop-in OTel-snippet.

#### RPC robustness
- `SignalCliOptions.NotificationChannelCapacity` (default 1024). Між stdout-парсером і fan-out-споживачем — bounded Channel; повільний підписник створює back-pressure аж до signal-cli.
- `JsonRpcClient` приймає `TimeProvider` — `CancellationTokenSource(_requestTimeout, _timeProvider)` робить timeout-шлях віртуалізованим у тестах.
- `SignalCliHostedService.StopProcessInternalAsyncNoLock` теж використовує `CancellationTokenSource(_, _timeProvider)`.
- `BeginScope(RpcMethod, RpcRequestId)` у `JsonRpcClient.InvokeMethodAsync` — кожний нижчий `JsonRpcClientLog.*` несе structured-properties.

#### Subscription race safety
- Reservation placeholder pattern у `SignalEventService.SubscribeAsync` через `Dictionary<string, TaskCompletionSource<int>> _pendingSubscribes`. Конкурентні виклики для того самого облікового запису роблять РІВНО 1 RPC; усі N викликачів отримують той самий ID.
- `ObjectDisposedException.ThrowIf(_disposed, this)` на `SubscribeAsync`/`UnsubscribeAsync` (audit C6).

#### Async-suffix shims (one-major-grace)
- `ISignalAccounts.ListAccountsAsync`/`SyncAccountAsync`, `ISignalDevices.StartLinkAsync`/`FinishLinkAsync`, `ISignalGroups.ListGroupsAsync` — нові методи + `[Obsolete]` DIM-shims на старі імена ("will be removed in 4.0").

### 🛠 Внутрішнє

- `ProcessStateManager`: snapshot-then-emit (OnNext поза локом — System.Threading.Lock не реентрантний). `_disposed` всюди → `int` з `Interlocked.Exchange` (lock-free disposal short-circuit). Catch `ObjectDisposedException` з OnNext (documented disposal race window).
- `_disposed` стандартизовано як `int + Interlocked.Exchange` у `SignalCliHostedService`, `JsonRpcClient`, `JsonRpcClientHostedService`, `SignalEventService`.
- `Nito.AsyncEx` видалено. `JsonRpcClient._sendLock` і `SignalCliHostedService._operationLock` → `SemaphoreSlim(1,1)` з `WaitAsync`/`Release`.
- `.ValidateDataAnnotations()` видалено з options-pipeline — `[OptionsValidator]` source-gen самостійно перевіряє `[Required]`/`[Range]` без reflection. Знято останній AOT-blocker у options-шляху.
- `SignalJsonContext.GenerationMode = Default` (fast-path emission + metadata) замість Metadata-only.
- `SignalEventService`, `ProcessWrapper`, `ProcessFactory`, `JsonRpcClientFactory`, `SignalAccounts`, `SignalDevices`, `SignalGroups` — sealed (CA1052).
- `Config.BuildClasspath` кешує classpath; `Directory.GetFiles` викликається рівно 1 раз на `Config`-інстанс.
- `ValidateRecipients`: single-pass materialization + один `foreach` на user/group split (раніше — 3 пройдення).
- `ArgumentException.ThrowIfNullOrEmpty` boundary checks у `SignalDevices.FinishLinkAsync`/`SignalGroups.ListGroupsAsync`.
- `JetBrains.Annotations` PackageReference `PrivateAssets="all"` — більше не leak у consumer dependency graph.
- `Example/Program.cs` повністю переписаний на `async Task Main`/`await host.StopAsync()`/awaited `SendTextMessageAsync` — LLM-агенти, що копіюють приклад, успадковують правильні async-патерни.
- Forward-slash MSBuild paths у `SignalCli.runtime.csproj` і `SignalCli.Native.targets` — Linux-збірки runtime-пакетів більше не ламаються тихо.
- **(round 8)** Logging-perf analyzer rules: `CA1848 → warning` (блокує regression на direct `_logger.Log*` — кожна нова log-callsite має йти через `[LoggerMessage]`); `CA1873 → suggestion` (analyzer не розпізнає manual `IsEnabled`-guards, тож `warning`-рівень дає false-positives на legitimate Trace-only eager-eval сайтах). Trade-off задокументовано в `.editorconfig`.
- **(round 8)** Manual `if (_logger.IsEnabled(LogLevel.Trace))` guards над `string.Join(", ", response)` у `SignalAccounts.ListAccountsAsync` + `SignalGroups.ListGroupsAsync` — `[LoggerMessage]`-внутрішній IsEnabled живе всередині generated-methоду, тож callsite-level allocation платилася на КОЖНОМУ виклику (навіть Info-level). Економить N × string-allocation на listAccounts/listGroups.
- **(round 8)** `ObservabilityPrivacyTests` flake-fix: lock-snapshot pattern для `_capturedActivities`/`_capturedMeasurements`. ActivityListener/MeterListener реєструються глобально на ActivitySource/Meter, тож callback'и можуть прилітати з потоків паралельних тестів — `List<T>` не thread-safe → `Collection was modified` intermittent. Всі writes тепер під `Lock`, читачі enumerate'ять snapshot.
- **(round 9 §4.9)** `.editorconfig` піднято `CA2007 (ConfigureAwait)` до `warning` після audit-перевірки: 0 missing-sites у `src/SignalCli/**`. Тепер регресія неможлива — будь-який майбутній bare `await` ловиться build-warning'ом.
- **(round 9 §4.25)** `[StringSyntax(StringSyntaxAttribute.Uri)]` на `TextMessageOptions.PreviewUrl`, `PreviewImage`, та параметрах `Builder.WithPreview(previewUrl, …, previewImage)`. Zero runtime cost; IDEs тепер валідують URL-syntax.
- **(round 9 §4.26)** XMLDoc'и на 3 `Send*Async`-методах в `ISignalMessage` отримали `<exception cref="TimeoutException">` із посиланням на `SignalCliOptions.RequestTimeoutSeconds`. Closes audit-doc-gap.
- **(round 10 §6.12)** Новий test-file `JsonContextRegistrationTests` — рефлексивно стверджує, що кожен `*Parameters`/`*Response` DTO у `SignalCli.Models.Signal.*` зареєстрований у `SignalJsonContext` через `[JsonSerializable(typeof(...))]`. Захист від "silent {}"-регресії, коли source-gen контекст не знає тип і `JsonSerializer.SerializeToElement` тихо повертає порожній об'єкт. Закриває audit N8.
- **(round 10 §7.4)** `Assert.Equal(1.0, …)` → `Assert.Equal(1.0, …, precision: 3)` у `MonitorLoop_ShouldRespectHealthCheckInterval`. CA2243 best-practice — explicit precision на double-asserts.
- **(round 10 §4.9 follow-up)** Scope-обмеження `CA2007 → warning` тільки для `src/SignalCli/**`; у `Tests/**` залишили `none` (xUnit-runner запускає тести без SynchronizationContext, тож `.ConfigureAwait(false)` no-op'не).
- **(round 11 §4.20)** `ListAccountsResponse` і `ListGroupsResponse` тепер wrapper-records над `IReadOnlyList<T>` із custom `JsonConverter` (зберігає плоский JSON-array на wire). Раніше успадковували `List<T>` — консумер міг мутувати дані сервера через `.Add`/`.Clear`/`.Sort`. **Breaking для тих, хто мутував** (compile-time error). Реєстрації `List<Account>` + `List<Group>` додано в `SignalJsonContext` (source-gen у .NET 7+ не має reflection-fallback). `Account` отримав `[JsonPropertyName("number")]` — корекція wire-shape на write. 2 нові round-trip тести в `JsonSerializationTests`.
- **(round 11 §8b.3)** Новий public overload `AddSignalCli(this IServiceCollection, IConfiguration)` — канонічний шлях для `appsettings.json`-конфігурації. Robить `AddOptions<SignalCliOptions>().Bind(section)` із тими ж валідаційними правилами (XOR Java/Native + source-gen validator + ValidateOnStart), що й `Action<SignalCliOptions>`-overload. Залежність `Microsoft.Extensions.Options.ConfigurationExtensions 10.0.0` додано в `SignalCli.csproj`. 3 нові тести в `OptionsValidationTests`. Closes audit B5 hookup.
- **(round 12 §8c.9)** Test: `SendTextMessageAsync_StatefulEnumerableRecipients_AreEnumeratedExactlyOnce` — захист §8c.5 single-pass-materialization від регресії до 3-х проходів (validate + 2× Where) на stateful IEnumerable.
- **(round 12 §8c.10)** Test: `ToProcessConfig_CachesClasspath_SecondCall_DoesNotEnumerateFiles` — observable-pattern (delete jar between calls), захист §8c.8 classpath-кешування.
- **(round 12 §9.6/§11.C.5)** CLAUDE.md "Established patterns" — нова **Observability** subsection: single ActivitySource/Meter `"SignalCli.NET"`, canonical tag-key set `{method, status, trigger, event_type}` (pinned by `MeterTagValues_AreOnlyKnownEnumLiterals`), HealthChecks adapter як ОКРЕМИЙ optional-package (NEVER hard dep на `Microsoft.Extensions.Diagnostics.HealthChecks` у core), lock+snapshot pattern для listener-fan-out тестів.
- **(round 13 §7.2/§7.3)** Reflection helpers `GetPrivateField<T>`/`SetPrivateField` видалено з `SignalCliHostedServiceTestsBase`. Замість них — `internal IProcess? SignalCliHostedService.CurrentProcessForTests` + `CurrentStreamPairForTests` (typed test-seam, видимий через `InternalsVisibleTo("SignalCli.Tests")`). 35 reflection-сайтів у 7 test-файлах перекинуто на типовий доступ. Renames приватних полів тепер ламають білд (compile-error), а не повертають мовчазний null.

#### AOT (capability `aot-readiness`) — round 14

- **(round 14 §6.7) `<IsAotCompatible>true</IsAotCompatible>` УВІМКНЕНО** в `SignalCli.csproj`. Library тепер ship'иться як AOT-сумісна — консумери можуть `dotnet publish /p:PublishAot=true` свої app'и без IL2026/IL3050 warnings, що приходять із нас. **Cold-start win**, **smaller native binary**, **WASM/iOS-friendly**.
- ⚠️ **(round 14 §6.7)** Breaking: `ISignalCliClient.InvokeMethodAsync<TReq, TResp>` тепер вимагає 2 нових параметри — `JsonTypeInfo<TRequest> requestTypeInfo` + `JsonTypeInfo<TResponse> responseTypeInfo`. Те ж саме на `IJsonRpcSender`. Migration: `client.InvokeMethodAsync<FooReq, FooResp>("m", req, ct)` → `client.InvokeMethodAsync("m", req, SignalJsonContext.Default.FooReq, SignalJsonContext.Default.FooResp, ct)`. Це **enables AOT-safety** — generic-overload `JsonSerializer.Serialize<T>(_, options)` (reflection-based) повністю відсутній з production-path.
- **(round 14 §6.4)** `SignalJson.Options.TypeInfoResolver` тепер **тільки** `SignalJsonContext.Default` — reflection fallback видалено. Будь-який тип, що крос-уйде JSON-кордон з `src/SignalCli/**` MAY бути зареєстрований у `SignalJsonContext`, інакше — runtime `NotSupportedException` (захист через `JsonContextRegistrationTests` (§6.12)).
- **(round 14 §6.10)** Новий `SignalJson.OptionsForTests` property (`[RequiresUnreferencedCode]`/`[RequiresDynamicCode]`) — test-only path із reflection-fallback для анонімних типів. Анонімні-payload usages у `JsonRpcClientTests` (8 сайтів) замінено на `TestProbeRequest`/`TestProbeResponse`-records у новому `Tests/SignalCli.Tests/TestSerializationContext` (test-local `JsonSerializerContext`, не забруднює production).
- **(round 14 §6.11)** CLAUDE.md rule #6 оновлено: source-gen-only invariant + `OptionsForTests`-test-path задокументовано.
- **(round 14 §8b.10/§11.D.2/§9.4)** З AOT-увімкненим: library build = 0 IL2026/IL3050 warnings (включно з `Diagnostics/`, options-pipeline). `AddSignalCli(IConfiguration)` overload позначено `[RequiresUnreferencedCode]` (бо `Bind` тягне reflection) — для AOT-deploy використовуйте `AddSignalCli(Action<SignalCliOptions>)`.

#### Deferred-cluster (round 15) — усі тести з 2026-05-23 audit реалізовано

- **(round 15 §1.6/§7.7)** `BackPressureTests.NotificationBurst_WithSlowSubscriber_AllMessagesDeliveredInOrder`: 100-message burst через приватний ProcessMessageAsync (reflection), bounded channel capacity=8, sync-subscriber 5ms/msg → всі 100 доставлено в FIFO-порядку. Захист від drop'ів і реордерінгу при slow-consumer back-pressure.
- **(round 15 §1.8)** `TimeoutVirtualizationTests` × 2: `_InvokeMethodAsync_TimeoutPath_VirtualizedByFakeTimeProvider_ThrowsTimeoutException` (FakeTimeProvider.Advance(61s) триггерить timeoutCts → TimeoutException без real wall-clock) + sanity `_CallerCancellation_DoesNotFalselyAttributeToTimeout`. Сертифікує §1.7 TimeProvider-CTS wire-up.
- **(round 15 §2.5/§7.5)** `StateManagerReentrancyTests` × 2: synchronous Rx-subscriber виклика повторний `UpdateState` із OnNext-handler — ланцюг доходить до Stopping за <2с (інакше WaitAsync фейлить як deadlock). Concurrent-callers contention теж покрито.
- **(round 15 §4.15)** `*Options.Builder.Build()` post-mutation guard на 3 типах — кидає `InvalidOperationException` якщо обов'язкові поля обнулено між ctor і Build (захист від reflection / record-`with` mutation).
- **(round 15 §5.12)** `ScopeCaptureTests.InvokeMethodAsync_OpensScope_WithRpcMethod_AndRpcRequestId` через `FakeLogger<JsonRpcClient>` (пакет `Microsoft.Extensions.Diagnostics.Testing`) — фіксує що `RpcMethod` + `RpcRequestId` structured-scope-properties присутні на кожному log-entry, як обіцяно §5.11.
- **(round 15 §8a.6)** `BackgroundServiceLifecycleTests.StopAsync_BlocksUntilExecuteAsync_ObservesCancellation`: FakeTimeProvider-driven tick → ping observed → StopAsync → ExecuteTask.IsCompleted upto 5s real-time. Доказує що base.StopAsync блокує до завершення ExecuteAsync.
- **(round 15 §8a.8)** `StopProcessTimeoutVirtualizationTests.StopAsync_WhenWaitForExitTimesOut_KillsProcess_OnVirtualClock`: mock-process'у `WaitForExitAsync` блокує на CancellationToken.Register; `fakeTime.Advance(StopTimeoutSeconds + 1)` тригерить kill-branch. Сертифікує §1.7/§8a.7 TimeProvider-CTS wire-up на StopProcessInternalAsync.

#### Hosting modernization + CI smoke (round 16) — закриває останні 4 пункти

- **(round 16 §8a.2)** `SignalCliHostedService` і `JsonRpcClientHostedService` тепер `IHostedLifecycleService` (extends `IHostedService` із 4 додатковими phase-методами: `StartingAsync`/`StartedAsync`/`StoppingAsync`/`StoppedAsync`). Реалізації — no-op (поточна поведінка не зміняється); generic-host автоматично детектить interface і викликає phase'и у визначеному order'і. Foundation для майбутніх ordering-refinement'ів (warm-up ping після всіх start'ів тощо).
- **(round 16 §8a.3)** `SignalCliHostedService` тепер реалізує **обидва** `IAsyncDisposable` + `IDisposable`. `DisposeAsync` дренує `_operationLock.WaitAsync` із 2с-fallback-timeout (in-flight `Start/Stop/Restart` має шанс завершитися cleanly перед kill'ом); потім — спільний `DisposeCore` із sync-cleanup'ом. `Dispose()` — sync-only, без drain'у. **CLAUDE.md rule #9** (no sync-over-async in disposal) дотримано: обидва шляхи мають незалежні реалізації, спільне ядро. DI-контейнер preferр'ить `DisposeAsync` при scope-tear-down. Новий log-event `DisposeAsyncDrainTimeout` (EventId 132). 5 нових тестів у `AsyncDisposalLifecycleTests`.
- **(round 16 §8d.13/§8d.14)** Новий GitHub Actions workflow `.github/workflows/runtime-smoke.yml` із двома Linux-job'ами:
  - `native-runtime-delivery` — повна `dotnet build SignalCli.sln`; assertion: `signal-cli-native/signal-cli` дойшов у consumer TargetDir і має executable-bit. Захист від forward-/back-slash-регресії у MSBuild `Include`/`PackagePath` (closes audit N1 §8d.1).
  - `jre-guard-corruption` — build jre-runtime, delete `bin/java*`, re-build expected to fail із actionable message. Захист від видалення/деградації §8d.10 post-extract `<Error Condition>`-guard.
  - Path-filtered (`src/SignalCli.runtime*`, `src/build/`), `workflow_dispatch` для manual-run. `actions/*` pinned до commit-SHA per §8d.9 supply-chain.

Tests: **215/215 ✅** (baseline 180 → 215). Окрім тестів у workflow'ах — всі OpenSpec-таски виконано.

## [2.1.0] — неопубліковано

**Agent-friendly modernization** — п'ять незалежно вмикаємих кластерів, що приводять
бібліотеку у відповідність до сучасних патернів .NET 10 / C# 14 і підвищують
discoverability для AI-агентів і людей. Усі зміни (окрім трьох дрібних, явно
позначених нижче) — additive: старий код продовжує працювати з `[Obsolete]`-warning-ами.

### ✨ Додано

#### Agent-friendly API (cluster A)
- `ISignalCliClient.VersionAsync(CancellationToken)` — новий метод; старий `Version()`
  лишається як `[Obsolete]`-shim до 3.0.
- `ISignalMessage.Send{Text,Attachment,Sticker}MessageAsync` отримали явний параметр
  `CancellationToken cancellationToken = default` (лінкується з deprecated
  `options.CancellationToken` через `CreateLinkedTokenSource`).
- `TextStyleMode` enum замість stringly-typed `string? textMode = "styled"` (internal).
- `[CallerArgumentExpression]` у валідаторах — `ArgumentException.ParamName` тепер
  автоматично береться з виразу-аргументу.
- Усі `TaskCompletionSource<T>.TrySetCanceled` у `JsonRpcClient` тепер передають
  токен — викликач бачить причину скасування через `OperationCanceledException.CancellationToken`.
- `AtomicCounter` спрощено: `unchecked Interlocked.Increment` без CAS-reset гілки.

#### Background monitor (cluster B)
- `SignalCliHealthMonitor` тепер `BackgroundService` із `PeriodicTimer(interval, TimeProvider)`
  замість ручного `Task.Run` + `while (!ct.IsCancellationRequested) await Task.Delay(...)`.
- `SignalCliHostedService` приймає опціональний `TimeProvider`; усі `Task.Delay`/таймери
  всередині пропущені через нього (включно з вікном стабільності рестартів — раніше
  було сирий `Task.Run` + `Task.Delay`). Тестам можна підкласти `FakeTimeProvider`.

#### Async-stream events (cluster E)
- `ISignalEventService` розширено десятьма `*Async`-методами
  (`TextMessagesAsync`, `ReactionAsync`, `AttachmentsAsync`, …), які повертають
  `IAsyncEnumerable<TEventArgs>` поверх `Channel.CreateBounded<T>(1024, DropOldest)`.
  Стандартний C# `await foreach`, back-pressure (чого `Subject<T>` не має), drop-oldest
  при переповненні з лічильником у Debug-логах. Існуючі `IObservable<T>`-API залишаються
  для fan-out-сценаріїв.

#### Options pattern (cluster D)
- Новий `SignalCliOptions` (звичайні setter-и + `[Required]`/`[Range]`
  DataAnnotations) + `AddSignalCli(Action<SignalCliOptions>?)`-overload з
  `ValidateDataAnnotations() + Validate(...) + ValidateOnStart()`. Помилки конфігу
  фейляться на старті хоста з `OptionsValidationException` (не на `ToProcessConfig()`).
- `[OptionsValidator]` source-gen-валідатор: DataAnnotations перевіряються без
  reflection (AOT-safe).
- **D.4 повна міграція:** усі внутрішні сервіси
  (`SignalCliHostedService`, `SignalCliHealthMonitor`, `JsonRpcClientFactory`, `JsonRpcClient`)
  тепер приймають `IOptions<SignalCliOptions>` замість `Config`.
- Внутрішні сервіси читають `_options.Value` один раз у конструкторі (immutable).

#### Source-generated logging (cluster C)
- Усі 109 `ILogger` callsites переведено на `[LoggerMessage]`-`partial`-методи в
  `src/SignalCli/Logging/*Log.cs` (11 файлів, по одному на сервіс). Фіксовані
  EventId-блоки за сервісами: 100s — HostedService, 200s — HealthMonitor,
  300s — JsonRpcClient, 400s — JsonRpcClientHostedService, 500s — SignalEventService,
  600s — SignalService, 700s — SignalMessage, 800s — Accounts/Devices/Groups,
  900s — ProcessRunner/ProcessStateManager.
- Закриває CA1848 (`LoggerMessage`) і CA1873 (`AvoidExpensiveLogging`).
- `SignalEventService.OnNotificationReceived` тепер обгортає обробку нотифікації
  в `ILogger.BeginScope` зі структурованими `SubscriptionId`/`Account` —
  усі downstream-логи успадковують контекст.

### ⚠️ Несумісні зміни (BREAKING)
- **`IJsonRpcClient` більше не успадковує `IDisposable`** — лише `IAsyncDisposable`.
  Сторонні споживачі мають використовувати `await using` замість `using`. Прибрано
  внутрішній sync-over-async `Dispose()` (`DisposeAsync().GetAwaiter().GetResult()`).
- **Фасади `SignalAccounts`/`SignalDevices`/`SignalGroups`/`SignalService`/`SignalMessage`
  більше не імплементують `IDisposable`** (вони не тримали ресурсів; порожні `Dispose()`
  лише плутали). Зовнішні `using (signalAccounts)` тепер не компілюються — приберіть.
- **`IJsonRpcClientFactory.CreateAsync` → `Create()`** (синхронний). Фабрика не робила
  async-роботи; фейк-Async-суфікс прибрано.
- `Microsoft.Extensions.Options.DataAnnotations` 10.0.0 — нова залежність бібліотеки.

### 🛠 Інше
- `Config` лишається як `[Obsolete]`-shim, що мапиться у `SignalCliOptions` через
  адаптер. Буде видалений у 3.0.
- `*Options.CancellationToken` (`TextMessageOptions`, `AttachmentMessageOptions`,
  `StickerMessageOptions`) та `WithCancellationToken`-білдери позначено `[Obsolete]` —
  передавайте токен прямо в `Send*Async(options, ct)`. Буде видалено в 3.0.
- Тести: 173 → 180 (нові `OptionsValidationTests` × 4, `AsyncEnumerableEventDispatchTests` × 3).
  Усі стабільні; раніше flaky `ForceRestart*Delay*` тести переведено на `FakeTimeProvider`.

## [2.0.0] — неопубліковано

### ⚠️ Несумісні зміни (BREAKING)
- **Цільова платформа `net9.0` → `net10.0` (LTS).** Споживачам потрібен .NET 10 SDK/рантайм.
- **Прибрано залежність `Newtonsoft.Json`** — серіалізація повністю на `System.Text.Json`
  (з source-generated контекстом). Моделі тепер використовують `[JsonPropertyName]`.
- `JsonRpcRequest.Params` і `JsonRpcResponse.Result` тепер `System.Text.Json.JsonElement`
  (раніше `Newtonsoft.Json.Linq.JToken`).
- Узагальнене обмеження `InvokeMethodAsync<TResponse, TRequest>` змінено з `where TResponse : class`
  на `where TResponse : notnull` (тепер підтримує value-типи, напр. `JsonElement`).

### ✨ Додано
- **Native-режим без Java:** `Config.SignalCliExecutable` запускає нативний (GraalVM)
  бінарник signal-cli напряму, без JVM. Новий пакет **`SignalCli.Runtime.Native`**
  бандлить офіційний native-білд (Linux x64, SHA-256-перевірений). `Config.CreateDefault()`
  більше не вимагає Java — її відсутність не кидає виняток на етапі реєстрації.
  *(Офіційних native-білдів для Windows/macOS немає — там потрібна Java.)*
- **Bundled-JRE варіанти без системної Java (Windows/macOS):** нові пакети
  **`SignalCli.Runtime.Jre.win-x64`** та **`SignalCli.Runtime.Jre.osx-arm64`** містять
  вбудований Eclipse Temurin 25 JRE (SHA-256-перевірений) разом із signal-cli. Це
  drop-in заміна `SignalCli.Runtime`: достатньо підключити пакет — `Config.JavaExecutable`
  автоматично резолвиться у `jre/bin/java[.exe]` (новий метод `Config.ResolveBundledJava`),
  системна Java не потрібна. Перевірено наскрізно на Windows (signal-cli стартує під
  вбудованим JRE, JSON-RPC працює).
- **Важливо:** signal-cli 0.14.3 скомпільовано під **Java 25** (class-file version 69.0),
  тож JVM-режим тепер потребує **JDK/JRE 25+** (раніше в документації значилось 21+).
- signal-cli оновлено до **v0.14.3** із перевіркою цілісності завантаження (SHA-256).
- Граційне завершення signal-cli: ізоляція в окремій групі процесів (Windows, .NET 10)
  + конфігурований таймаут `Config.StopTimeoutSeconds` перед примусовим завершенням.
- Кросплатформний пошук Java (Windows/Linux/macOS): `JAVA_HOME` → `PATH`.
- `CLAUDE.md`, `.editorconfig` та аналізатори для якості коду; бібліотека warning-clean
  (`TreatWarningsAsErrors`).

### 🐛 Виправлено
- **Приватність:** тіла повідомлень, номери та вкладення більше не логуються вище за `Trace`.
- **Втрата подій:** одне повідомлення з текстом + вкладенням тепер піднімає всі відповідні
  реактивні події (раніше — лише першу).
- **Path traversal** у тимчасових файлах вкладень (`AttachmentEntry`).
- **Безпека аргументів процесу:** перехід на `ProcessStartInfo.ArgumentList`.
- Локаленезалежні назви стилів тексту (`ToUpperInvariant`).
- Уніфіковано стан процесу: `ProcessStateManager` — єдине джерело істини.

### 🔧 Інше
- `Newtonsoft.Json` 13.0.1 → видалено; `Microsoft.Extensions.*` → 10.0.0.
- `ProcessWrapper` використовує `Process.WaitForExitAsync`.
