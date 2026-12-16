# Saúde do worker

O chart da plataforma cria liveness e readiness HTTP em `GET /health` na porta `8080` (`http`)
também para `kind: worker`. O worker sobe um Kestrel mínimo que serve **só** esse endpoint.

| Situação | `/health` |
| --- | --- |
| Todos os consumidores fazendo poll | `200 Healthy` |
| Nenhum consumidor iniciado ainda | `503 Unhealthy` |
| Consumidor parado (loop encerrado, falha) | `503 Unhealthy` |
| Consumidor travado: sem poll há mais de `KafkaSettings:HeartbeatTimeoutSeconds` (padrão 60 s) | `503 Unhealthy` |

Como funciona:

- `BaseKafkaConsumer` registra um heartbeat no `KafkaConsumerMonitor` a cada poll (no máximo a cada `ConsumerTimeoutMs`, padrão 100 ms) e marca o consumidor como parado ao sair do loop;
- `Worker/Health/KafkaConsumerHealthCheck` lê o monitor e responde unhealthy quando algum consumidor parou ou travou;
- broker fora do ar **não** deixa o worker unhealthy: o librdkafka reconecta sozinho e o poll continua; reiniciar o pod não resolveria.

Se o processamento de uma mensagem puder passar de 60 s, aumente `HeartbeatTimeoutSeconds` no
`appsettings.<amb>.json` do repositório de config.

Sem Kafka (`--useKafka false`), `/health` responde `Healthy` enquanto o processo estiver de pé.
