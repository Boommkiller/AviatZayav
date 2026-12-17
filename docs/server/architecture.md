# Модули
```mermaid
flowchart LR
 WPF -->|JSON, multipart| API
 API --> Domain
 API --> EF --> DB[(AviatZayav)]
 API --> Files[Закрытый каталог]
 API --> Students[API студентов электронной приёмной]
 API --> Analysis[Шаблон проверки документов]
```
Проверка двух запущенных программ по HTTP на loopback. Для других машин требуется доверенный HTTPS. Внешние вызовы из коробки выключены.

## Структура сервера
| Папка | Содержимое |
| --- | --- |
| `server/Api/Controllers` | `PortalController` (общая основа: текущий пользователь, роли, история, уведомления, сверка статуса) и группы запросов: `AuthController` (вход, профиль, услуги), `ApplicationsController` (заявления и решение), `DocumentsController` (вложения), `FinanceController` (назначения и выплаты), `NotificationsController` (уведомления и главная). |
| `server/Api/Contracts` | Тела запросов REST API. |
| `server/Api/Services` | Внешние подключения и правила: `StudentsApi`, `Analysis`, `Rules`, `ImageCheck`. |
| `server/Api/Infrastructure` | `Database` (EF Core), `Seed`, `Sessions`, `Fault`, `ErrorHandling`. |
| `server/Domain` | Сущности базы данных. |
