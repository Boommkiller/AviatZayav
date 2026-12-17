# Данные студентов
Источник — API электронной приёмной (Swagger: https://lx7dfnh2-5080.euw.devtunnels.ms/swagger/index.html), адрес в StudentsApi:BaseUrl.

| Шаг | Метод внешнего API | Что берём |
| --- | --- | --- |
| Вход студента | POST /api/Auth/login {"email","password"} | token (JWT на 24 часа) и user: displayName, applicantId, isStudent |
| Перепроверка при отправке заявления | GET /api/Auth/me с токеном студента | isStudent |
| Группа (необязательно) | GET /api/Students/{applicantId}/group с StudentsApi:ServiceToken | groupName |

Ключ привязки — applicantId, ФИО ключом не служит. isStudent=false останавливает действие (403). Истёкший токен требует повторного входа (401). При отказе доступа и сетевой ошибке последний подтверждённый статус остаётся без изменений, сбой не трактуется как отчисление (503).
Список GET /api/Students доступен только ролям Officer и Admin, поэтому сервер его не использует. Пароль студента на сервере AviatZayav не хранится, токен внешней системы живёт только в памяти сессии.
