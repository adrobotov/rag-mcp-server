# Скрипт для перевода markdown файлов и настройки мультиплатформенной сборки

## Задачи:
1. Перевести все markdown файлы на русский язык
2. Обновить скрипты сборки для всех платформ (Windows, Linux, macOS)
3. Настроить локальное тестирование для всех платформ

##Markdown файлы для перевода:

### Основные документы релиза:
- RELEASE_v0.1.2.md ✅ (уже на русском)
- RELEASE_v0.1.0.md (требуется перевод)
- RELEASE_STRATEGY.md ✅ (уже на русском)
- RELEASE_PUBLICATION_STATUS.md ✅ (уже на русском)
- RELEASE_COMPLETE.md ✅ (уже на русском)
- RELEASE_v0.1.2_PUBLISHED.md ✅ (уже на русском)
- CHANGELOG.md ✅ (уже на русском)

### Документация проекта:
- README.md (требуется перевод)
- CONTRIBUTING.md (требуется перевод)
- docs/ARCHITECTURE.md (требуется перевод)
- docs/API_REFERENCE.md (требуется перевод)
- docs/GETTING_STARTED.md (требуется перевод)
- docs/FAQ.md (требуется перевод)
- docs/GLOSSARY.md (требуется перевод)
- docs/LOAD_TESTING.md (требуется перевод)
- docs/PRODUCTION_DEPLOYMENT.md (требуется перевод)

### Документация компонентов:
- Core/README.md (требуется перевод)
- Cli/README.md (требуется перевод)
- Client/README.md (требуется перевод)
- Web/README.md (требуется перевод)
- MCPserver/README.md (требуется перевод)
- Tests/README.md (требуется перевод)
- Samples/README.md (требуется перевод)
- Benchmarks/README.md (требуется перевод)
- scripts/README.md (требуется перевод)

### Отчёты о работе:
- WORKFLOW_FIXES.md (требуется перевод)
- GITHUB_ACTIONS_FIX_SUMMARY.md (требуется перевод)
- CI_FIXES_APPLIED.md (требуется перевод)
- CI_FIX_VERIFICATION.md (требуется перевод)
- FINAL_RELEASE_REPORT.md (требуется перевод)
- FINAL_RELEASE_STATUS.md (требуется перевод)
- RELEASE_SUMMARY.md (требуется перевод)

### Документация CI:
- docs/CI_SERVICES.md (требуется перевод)
- docs/CI_FIX_SUMMARY.md (требуется перевод)
- docs/CI_WARNINGS_RESOLVED.md (требуется перевод)
- docs/CI_V0.1.1_FIXES.md (требуется перевод)
- docs/NODE20_DEPRECATION_RESOLVED.md (требуется перевод)
- docs/SPRINT2_SUMMARY.md (требуется перевод)
- docs/SPRINT3_SUMMARY.md (требуется перевод)
- docs/GITIGNORE_SUMMARY.md (требуется перевод)
- docs/PROJECT_COMPLETION_SUMMARY.md (требуется перевод)
- docs/PUBLICATION_SUMMARY.md (требуется перевод)

### Тестовые данные:
- testdata/setup.md (требуется перевод)
- testdata/faq.md (требуется перевод)

## Скрипты сборки для всех платформ:

### Текущее состояние:
- ✅ build-release.ps1 (Windows) - собран
- ✅ build-release.sh (Linux/macOS) - собран
- ❌ Требуется обновление для всех RID

### Требуется обновить:
1. build-release.ps1 - добавить сборку для всех платформ
2. build-release.sh - убедиться что работает на macOS
3. Создать универсальный скрипт сборки

## План действий:

### Этап 1: Перевод markdown файлов
- [ ] Перевести README.md
- [ ] Перевести CONTRIBUTING.md
- [ ] Перевестиdocs/*.md
- [ ] Перевести */README.md
- [ ] Перевести отчёты о работе

### Этап 2: Обновление скриптов сборки
- [ ] Обновить build-release.ps1 для всех платформ
- [ ] Обновить build-release.sh для macOS
- [ ] Создать скрипт локального тестирования для всех платформ

### Этап 3: Настройка локального тестирования
- [ ] Создать скрипт тестирования Windows
- [ ] Создать скрипт тестирования Linux
- [ ] Создать скрипт тестирования macOS
- [ ] Обновить документацию
