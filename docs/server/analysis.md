# Бланки заявлений и проверка через GigaChat

## Бланки
Шаблоны техникума лежат в `server/Api/Templates`: `social.docx` (социальная стипендия) и `aid.docx` (материальная помощь).
`GET /api/v1/applications/{id}/blank` возвращает бланк, заполненный по черновику: ФИО и группа из профиля, сегодняшняя дата,
для социальной стипендии выделена выбранная категория, для материальной помощи вписана причина после слов «в связи с».
Студент печатает бланк, подписывает и прикладывает скан (JPG/PNG до 5 МБ).

## Распознавание
При отправке заявления сервер передаёт скан в GigaChat (`Services/GigaChat.cs`, `Services/Analysis.cs`):
1. `POST https://ngw.devices.sberbank.ru:9443/api/v2/oauth` — токен доступа на 30 минут (кэшируется).
2. `POST /api/v1/files` — загрузка скана (`purpose=general`).
3. `POST /api/v1/chat/completions` — запрос к модели с вложением, ответ строго JSON:
```json
{"kind":"social","fullName":"Иванов Иван Иванович","group":"ИСП-21-1","category":"инвалид 3 группы","reason":null,"date":"2026-12-17","signed":true,"confidence":0.95}
```
4. `POST /api/v1/files/{id}/delete` — скан удаляется из хранилища GigaChat.

`Services/Rules.cs` решает, что дальше:

| Результат | Статус |
| --- | --- |
| Нет ключа, сбой сети, задержка больше 40 с, непонятный ответ, confidence < 0.6 | На рассмотрении, «Ручная проверка» |
| Не заявление или бланк другой услуги | На доработке, «Ошибка документа» |
| Нет подписи / не отмечена категория / нет причины / заявлению больше 60 дней | На доработке с пояснением |
| ФИО не совпало с профилем | На рассмотрении, «Ручная проверка» |
| Всё в порядке | На рассмотрении, «Сверено» |

Окончательное решение всегда за сотрудником.

## Настройки
| Ключ | Значение по умолчанию |
| --- | --- |
| `GigaChat:AuthKey` | — (обязателен; хранить только в user-secrets или переменной окружения `GigaChat__AuthKey`) |
| `GigaChat:Scope` | `GIGACHAT_API_PERS` |
| `GigaChat:Model` | `GigaChat-2-Max` |
| `GigaChat:BaseUrl` | `https://gigachat.devices.sberbank.ru/api/v1` |
| `GigaChat:OAuthUrl` | `https://ngw.devices.sberbank.ru:9443/api/v2/oauth` |
| `GigaChat:RootCertificate` | `Certificates/russian_trusted_root_ca.cer` рядом с Api.dll |
| `GigaChat:TimeoutSeconds` | `40` |

Ключ авторизации — это Base64 от `Client ID:Client Secret` из личного кабинета GigaChat API. Записать его для запуска из Visual Studio:
```powershell
dotnet user-secrets set "GigaChat:AuthKey" "<ключ авторизации>" --project server/Api
```
Сертификаты GigaChat выданы удостоверяющим центром Минцифры. Сервер доверяет корневому сертификату из `server/Api/Certificates`
только для этих запросов, в систему ничего устанавливать не нужно. Имя хоста проверяется всегда.

Проверить ключ и распознавание без запуска сервера:
```powershell
dotnet run --project tests/Analysis -- --live путь\к\скану.png 2 "Иванов Иван Иванович"
```
