# Event Platform MVP

Plataforma de eventos para el reto tecnico, implementada con arquitectura limpia, CQRS, mensajeria asincrona y un frontend minimo para validar el flujo end-to-end tanto en local como en AWS.

## Resumen

Componentes del proyecto:

- `EventService`: API `.NET 10` con Minimal API, Clean Architecture, DDD y CQRS
- `NotificationService`: worker `.NET 10` local y Lambda consumidora en produccion
- `Frontend`: `React 18 + TypeScript + Vite + Tailwind`
- `Infra local`: `PostgreSQL + Redis + RabbitMQ + MongoDB` con Docker Compose
- `Datos/cache administrados en produccion`: `Supabase PostgreSQL + Upstash Redis`
- `Infra AWS`: `Lambda + Function URL + SQS + DynamoDB + Secrets Manager + S3/CloudFront`

## Estado actual

Ya esta implementado y validado:

- `/health` publico
- todo `/events` protegido con JWT rol `Admin`
- persistencia de evento + zonas
- cache `events:list`
- busqueda avanzada de eventos por nombre, ubicacion, estado, rango de fechas y zona
- publicacion asincrona de `EventCreatedMessage`
- `NotificationService` con 4 canales simulados
- idempotencia local y en AWS
- frontend con formulario de registro, filtros avanzados y listado de eventos
- flujo local completo con Docker
- frontend publicado en `S3 + CloudFront`
- `EventService` publicado en `AWS Lambda`
- `NotificationService` preparado y desplegado como Lambda con trigger `SQS`

## URLs publicas

- Frontend: `https://dym0z0ec1m2fd.cloudfront.net`
- Backend: `https://rtkbmkl3xc56ki4ith4ortqxpe0mayzc.lambda-url.us-east-1.on.aws/`

## Integracion y despliegue continuo

El repositorio usa dos workflows de GitHub Actions:

- [`ci.yml`](/c:/DD/github/event-platform/.github/workflows/ci.yml)
  - valida backend `.NET`
  - compila frontend
  - verifica las imagenes Docker
- [`deploy.yml`](/c:/DD/github/event-platform/.github/workflows/deploy.yml)
  - corre solo en `push` a `main`
  - publica `EventService` en Lambda
  - publica `NotificationService` en Lambda
  - construye el frontend, sube `dist/` a S3 e invalida CloudFront

### Secrets requeridos en GitHub

Configurar en `Settings > Secrets and variables > Actions`:

- `AWS_ACCESS_KEY_ID`
- `AWS_SECRET_ACCESS_KEY`
- `AWS_REGION`
- `AWS_EVENTSERVICE_FUNCTION_NAME`
- `AWS_NOTIFICATIONSERVICE_FUNCTION_NAME`
- `AWS_S3_BUCKET_FRONTEND`
- `AWS_CLOUDFRONT_DISTRIBUTION_ID`
- `VITE_API_URL`
- `VITE_DEMO_JWT`

### Flujo recomendado

1. abrir `pull request`
2. dejar que `ci.yml` valide build y Docker
3. hacer merge a `main`
4. GitHub Actions ejecuta `deploy.yml`
5. AWS actualiza Lambdas, S3 y CloudFront

## Estructura

```text
event-platform/
|-- src/
|   |-- EventService/
|   |-- NotificationService/
|   |-- Shared/
|   `-- Frontend/
|-- docs/
|-- docker-compose.yml
|-- docker-compose.aws.yml
|-- Dockerfile.eventservice
|-- Dockerfile.notificationservice
|-- Dockerfile.frontend
|-- .env.example
`-- event-platform.sln
```

## Stack y patrones

- Minimal API
- Clean Architecture
- DDD
- CQRS con MediatR
- FluentValidation
- AutoMapper
- Cache-aside con Redis
- Retry y Circuit Breaker en broker
- Idempotencia por `messageId`
- Concurrencia optimista con `RowVersion`

## Prerrequisitos

| Herramienta | Requerido |
|---|---|
| .NET SDK | 10.x |
| Docker Desktop | si |
| Docker Compose v2 | si |
| Node.js | 20+ |
| cuenta Supabase | si para produccion |
| cuenta Upstash | si para produccion |
| cuenta AWS | si para produccion |

## Variables de entorno

Base:

- [`.env.example`](/c:/DD/github/event-platform/.env.example)
- [`src/Frontend/.env.example`](/c:/DD/github/event-platform/src/Frontend/.env.example)

### Variables necesarias para desarrollo local normal

| Variable | Uso |
|---|---|
| `POSTGRES_USER` | usuario del Postgres local |
| `POSTGRES_PASSWORD` | password del Postgres local |
| `POSTGRES_DB` | base local |
| `RABBITMQ_USER` | usuario local RabbitMQ |
| `RABBITMQ_PASS` | password local RabbitMQ |
| `JWT_KEY` | firma JWT local |
| `JWT_ISSUER` | issuer JWT |
| `VITE_API_URL` | URL base del frontend |
| `VITE_DEMO_JWT` | token demo usado por el frontend |
| `SWAGGER_ENABLED` | habilita Swagger local |

### Variables AWS opcionales desde local

Estas no son necesarias para `docker compose up --build` ni para F5 local normal.
Solo aplican si quieres hacer pruebas hibridas o ejecutar localmente contra recursos cloud:

- `AWS_REGION`
- `SecretsManager__Enabled`
- `EVENTSERVICE_SECRET_NAME`
- `NOTIFICATIONSERVICE_SECRET_NAME`
- `AWS_ACCESS_KEY_ID`
- `AWS_SECRET_ACCESS_KEY`
- `AWS_SESSION_TOKEN`
- `CONNECTIONSTRINGS__POSTGRES`
- `REDIS__CONNECTION`

En produccion publicada en AWS, las Lambdas no usan tu `.env` local:

- autentican con su rol IAM
- leen configuracion desde `Secrets Manager`

## Modos soportados

### Modo 1: Todo local con Docker

Este es el modo recomendado para validar el MVP completo en una sola maquina.

Levanta:

- `postgres`
- `redis`
- `rabbitmq`
- `mongodb`
- `event-service`
- `notification-service`
- `frontend`

Ejecutar:

```bash
docker compose up --build
```

En segundo plano:

```bash
docker compose up --build -d
```

URLs:

| Servicio | URL |
|---|---|
| Frontend | http://localhost:5173 |
| EventService | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| Health | http://localhost:8080/health |
| RabbitMQ UI | http://localhost:15672 |

Este modo valida:

- UI de registro
- validacion de formulario
- guardado en PostgreSQL local
- invalidacion de cache Redis local
- publicacion en RabbitMQ
- consumo en NotificationService
- idempotencia en MongoDB
- filtros avanzados sobre eventos publicados

### Reinicio del stack Docker

Si cambiaste `docker-compose.yml`, un `Dockerfile` o configuracion base, reinicia asi:

```bash
docker compose down
docker compose up --build -d
```

### Modo 2: F5 local + infraestructura Docker

Infraestructura minima:

```bash
docker compose up -d postgres redis rabbitmq mongodb
```

Luego correr desde el IDE:

- `EventService`
- `NotificationService`

Frontend opcional fuera de Docker:

```bash
cd src/Frontend
npm install
npm run dev
```

URL del frontend Vite:

- `http://localhost:5173`

### Modo 3: Produccion / demo cloud

Produccion usa:

- `EventService` en `AWS Lambda`
- `Lambda Function URL` como endpoint publico
- `NotificationService` en `AWS Lambda` con trigger `event-created.fifo`
- `Secrets Manager`
- `SQS`
- `DynamoDB`
- `Supabase PostgreSQL`
- `Upstash Redis`
- `S3 + CloudFront`

## Frontend

Ubicacion:

- [`src/Frontend`](/c:/DD/github/event-platform/src/Frontend)

Incluye:

- formulario de registro de eventos
- zonas dinamicas con `useFieldArray`
- validacion con `zod`
- integracion con `react-hook-form`
- cliente `axios` con interceptor JWT
- filtros avanzados por nombre, ubicacion, estado, fecha y zona
- listado de eventos para validar flujo y cache

Build:

```bash
cd src/Frontend
npm install
npm run build
```

Importante:

- el frontend publicado se construye con `VITE_API_URL`
- el token demo se toma desde `VITE_DEMO_JWT`
- la build debe subirse a S3 como:
  - `index.html`
  - `assets/...`

## JWT de demo

Todo `/events` requiere rol `Admin`.

Claims minimos:

```json
{
  "sub": "admin-001",
  "name": "Admin User",
  "role": "Admin",
  "iss": "event-platform"
}
```

Firma:

- `HS256`
- secret = `JWT_KEY`

## Endpoints principales

### Health

Publico:

```bash
curl http://localhost:8080/health
```

### Listar eventos

Requiere JWT y soporta filtros opcionales `name`, `location`, `status`, `fromDate`, `toDate` y `zoneName`:

```bash
curl "http://localhost:8080/events?name=Ultra&location=Bogota&status=Published" \
  -H "Authorization: Bearer TU_TOKEN"
```

### Crear evento

Requiere JWT:

```bash
curl -X POST http://localhost:8080/events \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer TU_TOKEN" \
  -d '{
    "name": "Evento Demo",
    "date": "2026-12-20T18:00:00Z",
    "location": "Bogota",
    "zones": [
      { "name": "VIP", "price": 120.00, "capacity": 50 },
      { "name": "General", "price": 45.00, "capacity": 200 }
    ]
  }'
```

## Flujo end-to-end esperado

1. el frontend llama `POST /events`
2. `EventService` persiste evento + zonas
3. invalida `events:list`
4. en desarrollo publica a RabbitMQ por MassTransit
5. en produccion envia el mensaje directamente a `event-created.fifo`
6. `NotificationService` consume el mensaje
7. verifica idempotencia
8. emite:
   - Email
   - SMS
   - WhatsApp
   - Push

## Produccion en AWS

### EventService

- Lambda `event-service`
- Function URL publica
- CORS solo desde [`Program.cs`](/c:/DD/github/event-platform/src/EventService/Program.cs)
- origen permitido actual:
  - `https://dym0z0ec1m2fd.cloudfront.net`

### NotificationService

- Lambda `notification-service`
- handler:
  - `NotificationService::NotificationService.Lambda.SqsFunction::FunctionHandler`
- trigger SQS:
  - `event-created.fifo`
- permisos minimos validados en la demo:
  - `AWSLambdaBasicExecutionRole`
  - `AWSLambdaSQSQueueExecutionRole`
  - `SecretsManagerReadWrite`
  - `AmazonDynamoDBFullAccess`

### Frontend

- bucket S3 con `index.html` y `assets/...`
- distribucion CloudFront publica:
  - `https://dym0z0ec1m2fd.cloudfront.net`

## Archivos clave

- [`src/EventService/Program.cs`](/c:/DD/github/event-platform/src/EventService/Program.cs)
- [`src/EventService/Endpoints/EventEndpoints.cs`](/c:/DD/github/event-platform/src/EventService/Endpoints/EventEndpoints.cs)
- [`src/EventService/Application/Commands/CreateEvent/CreateEventCommandHandler.cs`](/c:/DD/github/event-platform/src/EventService/Application/Commands/CreateEvent/CreateEventCommandHandler.cs)
- [`src/EventService/Application/Queries/GetEvents/GetEventsQuery.cs`](/c:/DD/github/event-platform/src/EventService/Application/Queries/GetEvents/GetEventsQuery.cs)
- [`src/EventService/Application/Queries/GetEvents/GetEventsQueryHandler.cs`](/c:/DD/github/event-platform/src/EventService/Application/Queries/GetEvents/GetEventsQueryHandler.cs)
- [`src/NotificationService/Lambda/SqsFunction.cs`](/c:/DD/github/event-platform/src/NotificationService/Lambda/SqsFunction.cs)
- [`src/NotificationService/Services/NotificationProcessor.cs`](/c:/DD/github/event-platform/src/NotificationService/Services/NotificationProcessor.cs)
- [`src/Frontend/src/pages/CreateEventPage.tsx`](/c:/DD/github/event-platform/src/Frontend/src/pages/CreateEventPage.tsx)
- [`src/Frontend/src/components/EventList.tsx`](/c:/DD/github/event-platform/src/Frontend/src/components/EventList.tsx)
- [`docker-compose.yml`](/c:/DD/github/event-platform/docker-compose.yml)

## Documentacion relacionada

- [`docs/architecture.md`](/c:/DD/github/event-platform/docs/architecture.md)
