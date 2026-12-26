# Оllama: локальный запуск LLM

## Установка

Скачайте Ollama с официального сайта или через пакетный менеджер:

```bash
curl -fsSL https://ollama.ai/install.sh | sh
```

## Запуск моделей

```bash
# Скачать и запустить модель
ollama run llama3.2

# Список доступных моделей
ollama list

# Удаление модели
ollama rm llama3.2
```

## API

Ollama предоставляет REST API:

```bash
# Генерация текста
curl http://localhost:11434/api/generate -d '{
  "model": "llama3.2",
  "prompt": "Почему небо голубое?",
  "stream": false
}'
```

## Эмбеддинги

Для генерации векторных представлений используйте:

```bash
curl http://localhost:11434/api/embed -d '{
  "model": "nomic-embed-text",
  "input": ["Текст для эмбеддинга"]
}'
```

## Настройка GPU

Установите CUDA и укажите переменную окружения:

```bash
export OLLAMA_NUM_GPU=99
```
