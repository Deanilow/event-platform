# Arquitectura - Event Platform MVP

## 1. Vista general

El sistema se divide en tres componentes principales:

- `EventService`: API HTTP para registrar y consultar eventos
- `NotificationService`: consumidor asincrono con idempotencia
- `Frontend`: interfaz React para registrar eventos y validar el flujo

La solucion soporta dos modos bien diferenciados:

- `Development`
  - todo el flujo corre localmente con Docker
- `Production`
  - frontend y backend corren publicados en AWS, con PostgreSQL y Redis administrados fuera de AWS

## 2. Arquitectura local

```mermaid
graph TD
    FE[Frontend React]
    ES[EventService]
    NS[NotificationService]
    PG[(PostgreSQL local)]
    RD[(Redis local)]
    RMQ[RabbitMQ]
    MG[(MongoDB)]

    FE --> ES
    ES --> PG
    ES --> RD
    ES --> RMQ
    RMQ --> NS
    NS --> MG
```

### Flujo local

1. el frontend llama a `EventService`
2. `EventService` guarda en PostgreSQL local
3. invalida cache en Redis local
4. publica `EventCreatedMessage` en RabbitMQ mediante MassTransit
5. `NotificationService` consume el mensaje
6. `NotificationService` valida idempotencia en MongoDB
7. `NotificationService` ejecuta los 4 canales simulados

## 3. Arquitectura de produccion

```mermaid
graph TD
    U[Usuario]
    CF[CloudFront]
    S3[S3]
    FURL[Lambda Function URL]
    ES[Lambda EventService]
    SQS[event-created.fifo]
    NS[Lambda NotificationService]
    PG[(Supabase PostgreSQL)]
    RD[(Upstash Redis)]
    DDB[(DynamoDB processed_messages)]
    SM[Secrets Manager]

    U --> CF
    CF --> S3
    CF --> FURL
    FURL --> ES
    ES --> PG
    ES --> RD
    ES --> SQS
    SQS --> NS
    NS --> DDB
    SM -.-> ES
    SM -.-> NS
```

### Flujo de produccion

1. el usuario entra al frontend publicado en CloudFront
2. el frontend consume la Function URL de `EventService`
3. `EventService` carga configuracion desde Secrets Manager
4. `EventService` guarda en Supabase PostgreSQL
5. `EventService` invalida cache en Upstash Redis
6. `EventService` envia `EventCreatedMessage` directo a `event-created.fifo`
7. `NotificationService` es invocado por el trigger SQS
8. `NotificationService` valida idempotencia en DynamoDB
9. `NotificationService` despacha notificaciones simuladas

## 4. Diagrama por capas

```mermaid
graph TD
    subgraph EventService
        EP[Endpoints Minimal API]
        EA[Application CQRS + MediatR]
        ED[Domain]
        EI[Infrastructure]
    end

    subgraph NotificationService
        NP[NotificationProcessor]
        NC[Canales]
        NR[NotificationRepository]
    end

    EP --> EA
    EA --> ED
    EA --> EI
    NP --> NC
    NP --> NR
```

## 5. Responsabilidades por componente

| Componente | Responsabilidad principal | Persistencia / dependencia |
|---|---|---|
| `EventService` | registrar eventos, consultar eventos, invalidar cache, publicar mensajes | PostgreSQL + Redis + broker |
| `NotificationService` | consumir `EventCreatedMessage`, evitar reprocesos, notificar | MongoDB local o DynamoDB prod |
| `Frontend` | capturar datos, validar formulario, consumir API | ninguna |

## 6. Persistencia por entorno

| Tipo | Development | Production |
|---|---|---|
| SQL | PostgreSQL local | Supabase PostgreSQL |
| Cache | Redis local | Upstash Redis |
| Broker | RabbitMQ | SQS FIFO |
| Idempotencia | MongoDB | DynamoDB |
| Secretos | appsettings / variables | Secrets Manager |

## 7. Seguridad

| Aspecto | Estado actual |
|---|---|
| Autenticacion | JWT Bearer |
| Autorizacion | `AdminPolicy` en todo `/events` |
| Endpoint publico | solo `/health` |
| Function URL | `Authorization type = NONE` |
| CORS | gestionado solo desde `Program.cs` |
| Origen permitido en produccion | `https://dym0z0ec1m2fd.cloudfront.net` |

## 8. Mensajeria

### Development

- `EventService` publica con `IPublishEndpoint.Publish(...)`
- MassTransit usa RabbitMQ
- `EventCreatedConsumer` delega en `NotificationProcessor`

### Production

- `EventService` ya no publica por la topologia MassTransit de AWS para el flujo principal
- `EventService` envia directamente a `event-created.fifo`
- `NotificationService` recibe por trigger SQS y ejecuta `SqsFunction`
- `SqsFunction` delega en `NotificationProcessor`

## 9. Idempotencia

La idempotencia vive en `NotificationService`.

Implementacion:

- antes de procesar un mensaje, se consulta si `MessageId` ya existe
- si existe, se omite el procesamiento
- si no existe, se procesan canales y luego se guarda el `MessageId`

Archivos clave:

- [`NotificationProcessor.cs`](/c:/DD/github/event-platform/src/NotificationService/Services/NotificationProcessor.cs)
- [`MongoNotificationRepository.cs`](/c:/DD/github/event-platform/src/NotificationService/Repositories/MongoNotificationRepository.cs)
- [`DynamoNotificationRepository.cs`](/c:/DD/github/event-platform/src/NotificationService/Repositories/DynamoNotificationRepository.cs)

## 10. Cache

Redis se usa solo en `EventService`.

Implementacion:

- `GET /events` intenta leer `events:list` desde cache
- si no existe, consulta base de datos y guarda el resultado por 5 minutos
- al crear un evento, se invalida `events:list`

Archivos clave:

- [`RedisCacheService.cs`](/c:/DD/github/event-platform/src/EventService/Infrastructure/Cache/RedisCacheService.cs)
- [`GetEventsQueryHandler.cs`](/c:/DD/github/event-platform/src/EventService/Application/Queries/GetEvents/GetEventsQueryHandler.cs)
- [`CreateEventCommandHandler.cs`](/c:/DD/github/event-platform/src/EventService/Application/Commands/CreateEvent/CreateEventCommandHandler.cs)

## 11. Resiliencia

| Patron | Donde | Detalle |
|---|---|---|
| Retry | configuracion MassTransit | 3 reintentos |
| Circuit Breaker | configuracion MassTransit | protege llamadas al broker |
| Cache-aside | `EventService` | evita consultas repetidas |
| Idempotencia | `NotificationService` | evita reproceso del mismo `MessageId` |
| Concurrencia optimista | `Event.RowVersion` | evita escrituras conflictivas |

## 12. Decisiones de arquitectura relevantes

### Cambio 1: `RDS` y `ElastiCache` fuera del despliegue final

Se reemplazaron por:

- `Supabase PostgreSQL`
- `Upstash Redis`

Motivo:

- evitar dependencia de VPC, NAT y endpoints privados
- simplificar Lambda en free tier

### Cambio 2: `API Gateway` fuera del flujo final

Se uso:

- `Lambda Function URL`

Motivo:

- menos complejidad para la demo
- suficiente para que el frontend publicado consuma el backend

### Cambio 3: publicacion directa a `event-created.fifo`

Inicialmente `EventService` publicaba usando `MassTransit` tambien en AWS.

Se cambio a envio directo por SQS en produccion porque:

- `NotificationService` en AWS consume con trigger directo sobre `event-created.fifo`
- eso elimina ambiguedad entre topologia MassTransit y cola real de produccion

## 13. Archivos clave de la arquitectura final

- [`src/EventService/Program.cs`](/c:/DD/github/event-platform/src/EventService/Program.cs)
- [`src/EventService/Endpoints/EventEndpoints.cs`](/c:/DD/github/event-platform/src/EventService/Endpoints/EventEndpoints.cs)
- [`src/EventService/Application/Commands/CreateEvent/CreateEventCommandHandler.cs`](/c:/DD/github/event-platform/src/EventService/Application/Commands/CreateEvent/CreateEventCommandHandler.cs)
- [`src/EventService/Infrastructure/Messaging/MassTransitConfig.cs`](/c:/DD/github/event-platform/src/EventService/Infrastructure/Messaging/MassTransitConfig.cs)
- [`src/NotificationService/Program.cs`](/c:/DD/github/event-platform/src/NotificationService/Program.cs)
- [`src/NotificationService/Lambda/SqsFunction.cs`](/c:/DD/github/event-platform/src/NotificationService/Lambda/SqsFunction.cs)
- [`src/NotificationService/Services/NotificationProcessor.cs`](/c:/DD/github/event-platform/src/NotificationService/Services/NotificationProcessor.cs)
- [`src/NotificationService/NotificationServiceComposition.cs`](/c:/DD/github/event-platform/src/NotificationService/NotificationServiceComposition.cs)
- [`src/Frontend/src/pages/CreateEventPage.tsx`](/c:/DD/github/event-platform/src/Frontend/src/pages/CreateEventPage.tsx)
