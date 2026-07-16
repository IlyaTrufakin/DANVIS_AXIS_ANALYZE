# DANVIS_AXIS_ANALYZE

[English](#english) | [Русский](#русский)

---

## Русский

Программа на C# (WPF) для парсинга файлов логов координат перемещения осей и вывода значений на графики в реальном времени.

### Основные функции
- **Визуализация осей**: Построение графиков для координат `C1`, `C2`, `X5`, `X6`.
- **Масштабирование и навигация**: Поддержка изменения масштаба (зума) с помощью колеса мыши и полосы прокрутки.
- **Интерактивный просмотр**: Отображение точных координат при наведении курсора на графики.
- **Интеллектуальная коррекция данных**:
  - Автоматическое исправление поврежденных значений в экспоненциальном (инженерном) формате (например, строка `2.0504E` автоматически дополняется и парсится как `2.0504e-5`).
  - Восстановление усеченных контроллером экспонент (например, восстановление реального значения `0.0000829696` из обрезанного до 7 символов `8.29696` с помощью алгоритма двухпроходного сглаживания по соседним точкам).

### Системные требования
- .NET 9.0 SDK
- Windows (с поддержкой WPF)

### Сборка и запуск
Сборка в режиме релиза:
```bash
dotnet build -c Release
```
Запуск исполняемого файла из папки:
`bin\Release\net9.0-windows\DANVIS_AXIS_ANALYZE.exe`

---

## English

A C# (WPF) application designed to parse motion coordinate log files and visualize the trajectory of axes in real-time charts.

### Key Features
- **Axis Visualization**: Renders clear charts for coordinates `C1`, `C2`, `X5`, and `X6`.
- **Zoom & Navigation**: Smooth zoom capability using the mouse scroll wheel and a horizontal scrollbar.
- **Interactive Inspection**: Hover over any point on the chart to view the exact coordinate values in real time.
- **Smart Data Correction**:
  - Automatically recovers broken scientific/engineering notation strings (e.g. converting truncated `2.0504E` into `2.0504e-5` to prevent parser crashes).
  - Reconstructs truncated exponents (e.g. correcting a float value like `8.29696` back to `0.0000829696`) using a forward-backward neighbor matching smoothing algorithm.

### Requirements
- .NET 9.0 SDK
- Windows OS (WPF support)

### How to Build & Run
Build the release version:
```bash
dotnet build -c Release
```
Run the executable located at:
`bin\Release\net9.0-windows\DANVIS_AXIS_ANALYZE.exe`
