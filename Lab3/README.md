# PiKPO_Labs

## Сравнение производительности REST API и GraphQL

Оба сервиса публикуют метрики OpenTelemetry на `/metrics`, которые собирает Prometheus. В Grafana на `http://localhost:3001` доступен дашборд **REST API vs GraphQL** со сравнением:

- количества запросов в секунду;
- задержки запросов p50 и p95;
- доли HTTP-ответов с кодом 5xx.

Временные ряды строятся по статусу ответа; запросы к `/metrics` исключены из сравнения. Для сбора данных запустите сервисы, Prometheus и Grafana через `docker compose up`.

GraphQL поддерживает вложенные поля `nutrition` и `dietary`, а выбор только нужных полей уменьшает размер ответа. Для запросов нескольких продуктов используйте `foodProductsByIds`: DataLoader объединяет загрузку ID в один запрос к MongoDB вместо отдельного обращения на каждый ID.

```graphql
query {
  foodProductsByIds(ids: ["id1", "id2"]) {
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

Пагинация `take` и выбор полей помогают ограничить объем ответа для списка. Выигрыш по задержке зависит от набора данных и нагрузки; для корректного сравнения REST и GraphQL используйте одинаковые фильтры, количество результатов и набор полей.

## Развертывание в Minikube

Манифесты Kubernetes находятся в `k8s/`. REST API и GraphQL запускаются по две реплики за счёт `Deployment`; MongoDB развертывается как `StatefulSet` с PVC, Redis — как отдельный сервис. Prometheus собирает метрики обоих API, состояние Kubernetes-ресурсов через kube-state-metrics и метрики узлов через node-exporter. Grafana автоматически подключает Prometheus и загружает дашборды сравнения API и мониторинга кластера.

Создайте кластер с control-plane, затем добавьте worker для проверки отказоустойчивости. Увеличенный интервал авто-паузы не даст Minikube остановить кластер во время лабораторной:

```bash
minikube start --driver=docker --nodes=1 --cpus=2 --memory=3072 --auto-pause-interval=24h
minikube node add --worker=true
```

На Minikube 1.39 worker может добавиться без конфигурации kubelet. Если `kubectl get nodes` не показывает `minikube-m02` в состоянии `Ready`, выполните на control-plane команду ниже и скопируйте выведенный `kubeadm join`:

```bash
K8S_VERSION=$(kubectl version --output=jsonpath='{.serverVersion.gitVersion}')
K8S_BIN="/var/lib/minikube/binaries/${K8S_VERSION}"
minikube ssh -- sudo "$K8S_BIN/kubeadm" token create --print-join-command
```

Выполните скопированный `kubeadm join ...` на worker, добавив путь к бинарникам Minikube (подставьте фактические token и hash из вывода):

```bash
minikube ssh -n m02 -- sudo env \
  PATH="$K8S_BIN:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin" \
  "$K8S_BIN/kubeadm" join control-plane.minikube.internal:8443 \
  --token <token> \
  --discovery-token-ca-cert-hash sha256:<hash>
kubectl wait --for=condition=Ready node/minikube-m02 --timeout=180s
```

Проверьте оба узла:

```bash
kubectl get nodes -o wide
```

Соберите образы и загрузите их в Minikube:

```bash
docker build -f Lab3/first_microserv.dockerfile -t lab3-food-rest:local Lab3
docker build -t lab3-food-graphql:local Lab3/FoodGraphQL
minikube image load lab3-food-rest:local
minikube image load lab3-food-graphql:local
```

Примените ресурсы и дождитесь готовности:

```bash
kubectl apply -k Lab3/k8s
kubectl -n lab3 rollout status statefulset/mongo --timeout=180s
kubectl -n lab3 rollout status deployment/redis --timeout=180s
kubectl -n lab3 rollout status deployment/foodselection-rest-api --timeout=180s
kubectl -n lab3 rollout status deployment/graphql-service --timeout=180s
kubectl -n lab3 rollout status deployment/kube-state-metrics --timeout=180s
kubectl -n lab3 rollout status daemonset/node-exporter --timeout=180s
kubectl -n lab3 rollout status deployment/prometheus --timeout=180s
kubectl -n lab3 rollout status deployment/grafana --timeout=180s
kubectl -n lab3 get pods -o wide
```

Для проверки откройте отдельные терминалы и выполните:

```bash
kubectl -n lab3 port-forward service/foodselection-rest-api 7210:8080
kubectl -n lab3 port-forward service/graphql-service 7212:8080
kubectl -n lab3 port-forward service/prometheus 9090:9090
kubectl -n lab3 port-forward service/grafana 3001:3000
```

REST API доступен по `http://localhost:7210/swagger`, GraphQL — по `http://localhost:7212/graphql`, Prometheus — по `http://localhost:9090/targets`, Grafana — по `http://localhost:3001` (первый вход: `admin` / `admin`). В Prometheus проверьте targets `FoodSelectionAPI`, `FoodGraphQL`, `kube-state-metrics` и `node-exporter`. В Grafana доступны дашборды **REST API vs GraphQL** и **Kubernetes Cluster Monitoring**. Второй показывает состояние узлов, CPU и память узлов, фазы Pod и желаемое/доступное число реплик Deployment.

### Проверка восстановления после отказа узла

MongoDB закреплена за основным узлом `minikube`, чтобы сохранить доступ к локальному PVC. Узнайте имя второго узла и убедитесь, что на нём есть реплики API:

```bash
kubectl get nodes
kubectl -n lab3 get pods -o wide
```

Остановите второй узел (замените имя на фактическое из `kubectl get nodes`), дождитесь пересоздания подов и проверьте доступность API через port-forward:

```bash
minikube node stop m02
kubectl wait --for=condition=Ready=Unknown node/minikube-m02 --timeout=180s
kubectl -n lab3 rollout status deployment/foodselection-rest-api --timeout=180s
kubectl -n lab3 rollout status deployment/graphql-service --timeout=180s
kubectl -n lab3 get pods -o wide
curl -i http://localhost:7210/api/FoodProduct
curl -i -H 'Content-Type: application/json' \
  -d '{"query":"{ foodProducts(take: 1) { id name } }"}' \
  http://localhost:7212/graphql
```

Убедитесь, что API продолжают отвечать, затем верните узел и проверьте восстановление всех реплик:

```bash
minikube node start m02
kubectl wait --for=condition=Ready node/minikube-m02 --timeout=180s
kubectl -n lab3 rollout status deployment/foodselection-rest-api --timeout=180s
kubectl -n lab3 rollout status deployment/graphql-service --timeout=180s
kubectl -n lab3 get pods -o wide
```
