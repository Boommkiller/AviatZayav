# Модель клиента
```mermaid
classDiagram
 MainWindow --> ViewModel
 MainWindow --> ApiClient
 ApiClient --> AuthApi
 ApiClient --> ServicesApi
 ApiClient --> ApplicationsApi
 ApiClient --> FinanceApi
 ApiClient --> NotificationsApi
 NotificationsApi --> Dashboard
 Dashboard --> Case
 Dashboard --> Payment
 Case <-- Details
 Details --> Grade
 Details --> FileInfoDto
```

## Структура клиента
| Папка | Содержимое |
| --- | --- |
| `client/Api` | `ApiClient` (HTTP, ошибки сервера) и группы запросов по разделам API. |
| `client/Models` | DTO ответов сервера и `ViewModel` окна. |
| `client/Views` | Экраны: вход, главная, услуги, форма, заявления, решение, уведомления, выплаты, назначения, профиль. |
| `client/Controls` | Общие элементы интерфейса, таблица с фильтрами, обработка ошибок. |
| `client/Infrastructure` | Журнал ошибок и режим проверки окон `--verify`. |
