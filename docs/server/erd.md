# Связи базы
```mermaid
erDiagram
 StudyGroup ||--o{ User : содержит
 StudyGroup ||--o{ Lesson : занятия
 User ||--o{ Lesson : ведёт
 Lesson ||--o{ Grade : ведомость
 User ||--o{ Grade : получает
 User ||--o{ Request : подаёт
 Service ||--o{ Request : вид
 Request ||--o{ Attachment : версии
 Request ||--o{ History : проверки
 Request ||--o{ Notice : сообщения
 Request ||--o| Award : назначение
 Award ||--o{ Payment : периоды
```
В User роль разделяет студентов и сотрудников. Уникальный ApplicantId хранит логическую ссылку на внешнюю таблицу. Решение и сверка отражены в History и Audit. В учебной версии дисциплина хранится в Lesson, требования в Service.
