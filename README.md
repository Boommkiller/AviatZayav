# AviatZayav
Учебная клиент-серверная система. До дня 9 не сливать ветки. В соседних каталогах AviatZayav (oskar) и AviatClient (pavel) используются разные рабочие копии.

## Запуск в Visual Studio 2022
Нужны Visual Studio 2022 версии 17.11 или новее, SDK .NET 8, компоненты «Разработка классических приложений .NET» и «ASP.NET и разработка веб-приложений».

1. Откройте файл **AviatZayav.sln** двойным щелчком или через «Файл → Открыть → Проект или решение». В обозревателе решения появятся два проекта, сервер **Api** и приложение **Permaviat**.
2. Рядом с зелёной кнопкой запуска выберите **Api + Permaviat** и нажмите **F5**. Откроются [Swagger](http://127.0.0.1:5188/swagger/index.html) и окно входа. Для остановки обоих проектов нажмите **Shift+F5**.
3. Если профиль не отображается, откройте свойства решения → «Настройка запускаемых проектов» → «Несколько запускаемых проектов». Выберите действие «Запуск» для обоих проектов, первым поставьте Api. [Настройка общего профиля в Visual Studio](https://learn.microsoft.com/ru-ru/visualstudio/ide/how-to-set-multiple-startup-projects?view=vs-2022).

В ZIP обе папки уже расположены рядом. При загрузке из GitHub сохраните их в одном родительском каталоге.

~~~sh
git clone --branch oskar https://github.com/oskar1269/AviatZayav.git AviatZayav
git clone --branch pavel https://github.com/oskar1269/AviatZayav.git AviatClient
~~~

До объединения веток решение и профиль запуска ссылаются на ../AviatClient/client/Permaviat.csproj. После слияния в день 9 замените этот путь на client/Permaviat.csproj в обоих файлах.

Профиль Api использует SQLite в AviatZayav/Data и каталог documents внутри него. Схема в docs/server/001-initial.sql. Инициализация EnsureCreated рассчитана на новую БД, не выполняет обновлений существующих схем. Не публиковать Data.
Только вымышленные данные. Логины student, other, applicant (не студент), staff, finance. У каждого учебный пароль Demo-2026! при первом запуске. DemoPassword меняет начальный пароль до создания БД. Сессии на два часа в памяти процесса. Это учебная конфигурация для loopback.
## Проверка в Swagger
POST /api/v1/auth/login — тело {"login":"student","password":"Demo-2026!"}. Скопировать значение token в Authorize. GET /api/v1/services. POST /api/v1/applications с {"serviceId":2,"reason":"Учебная справка"}. В POST /api/v1/applications/{id}/documents передать id, текущую version и PNG/JPG в поле file. Для POST /api/v1/applications/{id}/submit взять новую version из ответа загрузки. Проверить GET /api/v1/applications/{id}. Переключиться на staff через повторный вход и Authorize. Указать версию и решение. После одобрения роль finance видит назначения. Все денежные операции учебные.
## Подключения
Тестовый справочник Demo работает автономно. Реальный источник только после согласования одного метода по docs/server/registry.md. Переменные Registry__Mode=Live и Registry__BaseUrl (HTTPS), при необходимости Registry__Key. Для клиентского доступа по сети требуются доверенный TLS-сертификат и адрес ASPNETCORE_URLS. Доступ вне loopback по HTTP запрещён. До открытия сети заменить демонстрационные профили и настроить защищённое хранение.
Внешний анализ выключен, шаблон в docs/server/analysis.md. Без ключа заявка с файлом уходит на ручную проверку. Без файла для социальной стипендии или помощи возвращается на доработку. Встроенной модели нет. Академическая сверяется по ведомости.
Для PostgreSQL собрать dotnet build server/Api -p:Postgres=true и установить ConnectionStrings__Postgres на пустую учебную базу до запуска DLL. Проверена компиляция этого варианта, работа с живой PostgreSQL не проверялась.
## Проверки
После сборки Debug выполнить python tests/server/smoke.py и dotnet run --project tests/Analysis. Первая проверка использует временную SQLite и локальную копию контракта реестра. Вторая использует тестовый HTTP-обработчик. Для теста WPF нужен отдельный локальный стенд, см. docs/client/run.md в ветке клиента. Роли авторов соответствуют распределению задач.
