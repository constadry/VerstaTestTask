# Протокол разработки через тесты

> **Статус:** обязательный процесс для реализации Delivery Orders. Он дополняет [SPEC.md](SPEC.md), а не заменяет функциональные требования.

## 1. Цель и граница гарантии

Цель — построить разработку вокруг цикла **Red → Green → Refactor**, а не написать тесты как посмертное подтверждение уже существующего кода.

В этом проекте главный риск для LLM — реализатор может, зная свой код, ослабить или сузить тест до уже работающего сценария. Поэтому acceptance-уровень строится с разделением ролей:

1. независимый Test Author сначала формулирует наблюдаемое поведение и пишет тест;
2. Implementer видит уже принятый тест и делает его зелёным минимальным кодом;
3. независимый Reviewer пытается опровергнуть решение граничными и скрытыми проверками.

Одних инструкций модели для этого недостаточно. Реальная независимость появляется только при разных свежих контекстах, разных worktree/ветках и правах на изменение файлов. До появления удалённого Git-репозитория это дисциплина процесса; после его появления её надо технически закрепить правилами review и CI из раздела 8.

## 2. Источник истины

- Поведение задают SPEC.md, UI-BRIEF.md и идентификаторы сценариев SC-01…SC-04, а не текущая реализация.
- Каждый acceptance-тест получает постоянный идентификатор TC-… и ссылку на сценарий или раздел спецификации.
- Если production-код и принятый контрактный тест расходятся, код считается неверным, пока не согласован Test Change Request.
- Тест должен называть пользовательский результат, а не внутренний метод, класс или алгоритм. Например: «POST valid order returns 201 and Location», а не «OrderService calls SaveAsync».

## 3. Роли и чистые границы

| Роль | Что получает | Что может менять | Чего не делает |
|---|---|---|---|
| Test Author | Только README, SPEC, UI brief, эту инструкцию, матрицу TC и минимальный test scaffold. Не получает feature-source и прошлые реализации. | Матрицу, accepted server/UI contract tests и их fixture. | Не пишет production-код и не подгоняет тест под существующую реализацию. |
| Implementer | Спецификацию, уже принятые тесты и их публичный output. | Production-код, configuration, migrations и дополнительные локальные unit tests. | Не меняет принятые acceptance-тесты, их assertions или fixtures. |
| Reviewer | Спецификацию, accepted tests, production diff, отчёты и отдельный hidden suite. | Скрытые/adversarial tests, review-комментарии и решение по TCR. | Не принимает «зелёный» статус только по словам Implementer-а или по line coverage. |

**Рекомендованный запуск со слабой моделью:** сильная модель в новом изолированном контексте выполняет роль Test Author; более слабая модель — Implementer; ещё один свежий сильный контекст — Reviewer. Не передавать Implementer-у рассуждения Test Author о предполагаемом устройстве кода: ему достаточно спецификации и самих tests-as-contract.

Разрешён единственный bootstrap до первого red: создать solution, пустой web-host, test project, React/Vite app, runner, lockfiles и безопасную fixture-точку. В bootstrap нельзя добавлять endpoint, доменное правило, persistence или Kafka-flow.

## 4. Владение тестами

Целевая структура:

~~~text
tests/
  DeliveryOrders.Tests/
    Contract/          HTTP/API acceptance tests — Test Author
    Integration/       PostgreSQL/outbox acceptance tests — Test Author
    Unit/              малые design tests — Implementer может добавлять
    Support/           fixture только для Contract/Integration — Test Author
src/DeliveryOrders.Web/ClientApp/src/
  .../*.acceptance.test.tsx   UI acceptance tests — Test Author
  .../*.unit.test.tsx         UI unit tests — Implementer может добавлять
~~~

После принятия Contract, Integration и UI acceptance файлов Implementer не имеет права их править. Новый тест допустим, но не должен заменять, ослаблять или обходить принятый. Изменение этих файлов требует Test Change Request из раздела 7.

## 5. Ворота каждой вертикальной части

Нельзя реализовать весь backend, а затем «обложить» его тестами. Каждая часть идёт до следующей только после пяти ворот.

| Ворота | Кто действует | Требуемый результат |
|---|---|---|
| Specify | Test Author | В матрице есть TC-ID, ссылка на требование, примеры valid/invalid входа и наблюдаемый результат. |
| Red | Test Author | Новый тест компилируется и запускается, но падает именно на отсутствующем или неверном поведении. В evidence сохранены команда, имя теста и вывод. |
| Green | Implementer | Минимальный production diff делает новый и весь прежний relevant suite зелёными. Accepted tests не меняются. |
| Refactor | Implementer | Улучшение дизайна без изменения observable behavior; весь relevant suite остаётся зелёным. |
| Challenge | Reviewer | Граничные/скрытые тесты и mutation review не находят незафиксированную ошибку; либо создаётся новый TC и цикл повторяется. |

Валидный red — ответ 404/400/500 вместо ожидаемого API-результата, неверный payload или отсутствующее UI-состояние. Невалидный red — ошибка компиляции, отсутствующий package, skipped test, падение контейнера/fixture до вызова SUT либо намеренно неверный assertion без связи с требованием.

Для каждого TC в task transcript или CI оставляется короткая запись:

~~~text
TC-ORD-001 | requirement: SC-01, §7
red:   <exact command>, <test name>, <observed failure>
green: <exact command>, <test name>, passed
review: reviewer / hidden suite / mutation report link
~~~

## 6. Обязательная матрица проверки

| TC-ID | Требование | Наблюдаемая проверка |
|---|---|---|
| TC-ORD-001 | SC-01, §7 | POST валидного заказа возвращает 201, Location на detail, UUID/номер/UTC-дата и нормализованные поля в response. |
| TC-ORD-002 | §6, §7 | Каждое отсутствующее или whitespace-only обязательное поле возвращает 400 ProblemDetails с ошибкой нужного поля. |
| TC-ORD-003 | §5–6 | Проверяются trim, границы 2/100 и 5/250, вес 0/negative/maximum, недопустимый четвёртый знак после запятой и отсутствие float/double-потери точности. |
| TC-ORD-004 | §6 | PickupDate «сегодня» в Europe/Moscow допустима, «вчера» недопустима; время берётся из управляемого TimeProvider. |
| TC-ORD-005 | §5 | База защищает уникальность публичного номера; параллельное создание не даёт дубликат. |
| TC-ORD-006 | SC-02, §7 | Список отсортирован createdAtUtc DESC, затем id DESC; page/pageSize/maximum и totalCount корректны; новый заказ достижим в списке. |
| TC-ORD-007 | SC-03, §7 | Detail возвращает весь read-only DTO; неизвестный id возвращает 404 ProblemDetails. |
| TC-OUT-001 | SC-01, SC-04, §5, §8 | Один commit создаёт и Order, и OutboxMessage; payload имеет разрешённые поля и не содержит адресов. |
| TC-OUT-002 | §8 | processedAtUtc выставляется только после Kafka acknowledgement; ошибка увеличивает attempts, сохраняет безопасную диагностику и не помечает message processed. |
| TC-UI-001 | SC-01, §10 | React показывает inline validation, отправляет valid form, показывает toast и переходит к карточке. |
| TC-UI-002 | SC-02–03, §10, §12 | UI имеет loading, empty при Seed__DemoOrders=false, API error и 404 states; карточка не содержит управляющих редактированием элементов. |
| TC-OPS-001 | SC-04, §11 | В Docker Compose создаётся заказ, readiness отвечает корректно, worker публикует одно допустимое событие в orders.created.v1. |
| TC-OPS-002 | §11 Demo seed | Чистый Demo Compose получает ORD-DEMO-001…003 с будущими датами от контролируемого TimeProvider и без OutboxMessages; повторный запуск не дублирует их, а production/test seed не запускают. |

Матрица является минимумом. Test Author добавляет отдельный TC при каждом новом уточнении требования, а не прячет несколько независимых правил в одном happy-path test.

## 7. Test Change Request

Принятый тест меняют только через документированный TCR. Допустимы ровно три причины:

1. пользователь явно изменил требование;
2. тест противоречит утверждённой спецификации;
3. в тесте есть технический дефект или недетерминированность, доказанная отдельным воспроизведением.

Причина «моя реализация работает иначе» недопустима.

TCR должен содержать:

~~~text
TCR-ID:
затронутые TC-ID:
ссылка на изменившееся требование или точную ошибку теста:
предлагаемый diff теста:
воспроизведение прежнего red/дефекта:
одобрение Test Author или независимого Reviewer:
~~~

До одобрения Implementer исправляет production-код, а не тест. История TCR остаётся в pull request или task transcript.

## 8. Техническое закрепление независимости

Когда появится Git hosting, нужно настроить не символические, а реальные ограничения:

1. Test Author и Implementer работают в разных worktree/ветках; Implementer получает merge accepted tests перед началом green.
2. CODEOWNERS/правила review защищают Contract, Integration, Support и acceptance UI tests; Implementer не может самостоятельно merge их изменение.
3. CI отклоняет diff accepted test files без ссылки на одобренный TCR.
4. Reviewer запускает hidden suite из приватной ветки или отдельного безопасного workspace, недоступного Implementer-у.
5. Protected branch требует зелёных public tests, review и отчёта mutation testing.

Если платформа этого пока не поддерживает, нельзя заявлять, что независимость технически гарантирована. Нужно явно приложить transcript трёх ролей и передать hidden suite Reviewer-у отдельно от рабочей папки Implementer-а.

## 9. Слои тестов и реальные зависимости

### Contract и integration

- HTTP contract tests обращаются к публичным endpoints, status codes, headers и JSON. Они не mock-ают repository, validator или domain-service.
- Integration tests используют реальный PostgreSQL через Testcontainers или эквивалентный изолированный контейнер; применяются migrations, проверяются транзакция и DB constraints.
- Для worker допустим fake Kafka producer только на уровне контролируемой внешней зависимости: он подтверждает ack/failure. Реальный Kafka-topic обязателен в Docker smoke, но отдельный consumer не нужен.
- В тестовых сценариях вводятся TimeProvider, generator public order number и producer abstraction. Это управляемые seam для времени/внешних эффектов, а не возможность заменить доменные правила mock-ами.

### UI

- Vitest и React Testing Library обязательны для TC-UI-001/002, а не выполняются «если останется время».
- Минимум один Playwright browser smoke запускается против Compose: создать заказ через форму, увидеть карточку, увидеть его в списке.
- Проверять видимый текст, доступные label/role и пользовательский переход, а не private state React-компонентов.

### Unit

Unit tests дополняют, но не подменяют acceptance suite. Для validator, serialisation event и retry state machine применяются table-driven cases; unit test не должен быть единственным доказательством HTTP/UI behavior.

## 10. Mutation testing и adversarial review

Перед завершением feature/PR Reviewer запускает Stryker.NET на критических модулях: validation Orders, создание outbox payload и переходы dispatcher. Начальный порог — не ниже 80% mutation score; каждый surviving mutant в этих модулях либо получает новый тест, либо имеет явно записанное и одобренное обоснование.

Line coverage можно публиковать как диагностику, но она не является критерием готовности. Полезные adversarial проверки включают:

- пробелы, крайние длины и Decimal с 3/4 знаками;
- смену дня по Europe/Moscow;
- конкурирующее создание и DB unique constraint;
- Kafka failure/ack/retry и порядок processedAtUtc;
- отсутствие адресов в event;
- прямой UI-переход на 404 и медленный/ошибочный API.

Mutation testing не доказывает отсутствие ошибок, но помогает выявить assertion, который формально проходит и не замечает намеренно внесённую ошибку. Это особенно полезно против «тестов, написанных под свой код».

## 11. Последовательность первого запуска

1. Создать только bootstrap и проверить, что runners запускаются.
2. Test Author оформляет TC-ORD-001 и TC-ORD-002, показывает валидный red.
3. Implementer делает POST и validation зелёными; Reviewer проверяет boundary cases.
4. По тому же циклу добавить detail/list, PostgreSQL constraints, outbox, UI и Docker/Kafka smoke.
5. Перед handoff прогнать полный public suite, hidden suite, mutation report, Compose smoke и заполнить evidence.

Ни один шаг не позволяет переносить написание acceptance-тестов «на конец».

## 12. Готовые роли для будущего запуска

### Задание Test Author

~~~text
Ты — независимый Test Author проекта Delivery Orders.
Прочитай README.md, docs/SPEC.md, docs/UI-BRIEF.md и docs/TDD-PROTOCOL.md.
Не открывай и не меняй production-source. Работай только в разрешённых acceptance-test
файлах и матрице TC.

Выбери следующую не реализованную вертикальную часть. Сначала запиши TC-ID, ссылки
на требования, valid/invalid примеры и наблюдаемый результат. Напиши black-box test,
запусти его и представь команду с доказательством meaningful red. Не пиши code-path,
mock внутренней бизнес-логики или workaround для существующего поведения.
~~~

### Задание Implementer

~~~text
Ты — Implementer проекта Delivery Orders.
Прочитай README.md, docs/SPEC.md и docs/TDD-PROTOCOL.md. Прими уже созданный
acceptance-test как неизменяемый контракт. Не меняй Contract, Integration, Support
и UI acceptance-test файлы.

Убедись, что red является поведением, а не сломанной сборкой. Реализуй минимальный
production-code, который делает данный TC и весь relevant public suite зелёными.
Можешь добавлять маленькие unit tests. После green выполни безопасный refactor без
изменения observable behavior. Если тест противоречит спецификации, создай TCR,
а не редактируй тест.
~~~

### Задание Reviewer

~~~text
Ты — независимый Reviewer проекта Delivery Orders.
Прочитай спецификацию, матрицу TC, принятые public tests и production diff.
Не доверяй утверждению о готовности без запуска проверок.

Запусти hidden/adversarial suite вне workspace Implementer-а. Проверь границы,
конкурентность, TimeProvider/Europe-Moscow, PostgreSQL constraint,
outbox/Kafka ack/failure, demo seed только в Demo и отсутствие адресов в event. Запусти Stryker.NET на
затронутых critical modules, рассмотри surviving mutants. Одобри изменения теста
только при валидном TCR и сообщи либо evidence ready, либо конкретные TC для нового red.
~~~
