# Модель клиента
```mermaid
classDiagram
 MainWindow --> ViewModel
 MainWindow --> Api
 Api --> Dashboard
 Dashboard --> Case
 Dashboard --> Payment
 Case <-- Details
 Details --> Grade
 Details --> FileInfoDto
```
