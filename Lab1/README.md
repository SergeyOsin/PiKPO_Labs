# PiKPO_Labs

## Сравнение производительности REST API и GraphQL

Оба сервиса публикуют метрики OpenTelemetry на `/metrics`, которые собирает Prometheus. В Grafana на `http://localhost:3001` доступен дашборд **REST API vs GraphQL** со сравнением:

- количества запросов в секунду;
- задержки запросов p50 и p95;
- доли HTTP-ответов с кодом 5xx.

Временные ряды строятся по статусу ответа; запросы к `/metrics` исключены из сравнения. Для сбора данных запустите сервисы, Prometheus и Grafana через `docker compose up`.

В GraphQL-модели пищевые значения сгруппированы во вложенные поля `nutrition` и `dietary`. Запрашивайте только необходимые поля, чтобы не передавать лишние данные:

```graphql
query {
  foodProducts(take: 10) {
    name
    nutrition {
      calories
      protein
    }
    dietary {
      isVegan
    }
  }
}
```

Это уменьшает размер GraphQL-ответа; фактическое преимущество по времени зависит от запроса и данных.
