# Модули
```mermaid
flowchart LR
 WPF -->|JSON, multipart| API
 API --> Domain
 API --> EF --> DB[(AviatZayav)]
 API --> Files[Закрытый каталог]
 API --> Registry[Статус абитуриента]
 API --> Analysis[Шаблон проверки документов]
```
Сервер и миграции находятся в ветке oskar, клиент и сценарий выступления в pavel. Проверка двух запущенных программ по HTTP на loopback. Для других машин требуется доверенный HTTPS. Внешние вызовы из коробки выключены.
