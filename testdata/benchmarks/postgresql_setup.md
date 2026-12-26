# Установка и настройка PostgreSQL

## Системные требования

PostgreSQL 16 требует минимум 2 ГБ оперативной памяти и 1 ГБ свободного места на диске.

## Установка на Ubuntu

```bash
sudo apt update
sudo apt install postgresql-16 postgresql-contrib-16
sudo systemctl enable postgresql
sudo systemctl start postgresql
```

## Настройка аутентификации

Файл `pg_hba.conf` определяет методы аутентификации:
- `md5` — парольная аутентификация
- `scram-sha-256` — улучшенная парольная аутентификация
- `peer` — системная аутентификация для локальных подключений

## Создание базы данных

```sql
CREATE DATABASE mydb WITH OWNER = postgres;
CREATE USER myuser WITH ENCRYPTED PASSWORD 'secure_password';
GRANT ALL PRIVILEGES ON DATABASE mydb TO myuser;
```
