# AgentBotDemo

Proyecto independiente para demostrar la lógica básica de **Agent Bots estilo Chatwoot** usando:

- ASP.NET Core Web API
- PostgreSQL
- Docker Compose
- AgentBot
- AgentBotInbox
- Webhook
- Gemini API
- Pruebas con Postman

La idea del flujo es:

```txt
Mensaje incoming simulado
        ↓
Se busca si el inbox tiene un AgentBot asignado
        ↓
Se manda un POST al outgoingUrl del AgentBot
        ↓
El webhook recibe el evento message_created
        ↓
El webhook manda el texto a Gemini
        ↓
Gemini responde
        ↓
La API devuelve la respuesta en Postman
```

## 1. Configurar Gemini

Copiá el archivo de ejemplo:

```powershell
copy .env.example .env
```

Editá `.env` y pegá tu API key:

```env
GEMINI_API_KEY=TU_API_KEY_REAL
GEMINI_MODEL=gemini-2.5-flash
```

No subás `.env` al repositorio.

## 2. Levantar con Docker

Desde la carpeta del proyecto:

```powershell
docker compose up --build
```

La API queda en:

```txt
http://localhost:5114
```

PostgreSQL queda expuesto localmente en:

```txt
Host: localhost
Port: 5432
Database: agentbot_demo
User: agentbot_user
Password: agentbot_password
```

## 3. Crear Agent Bot

En Postman:

```http
POST http://localhost:5114/api/agent-bots
```

Body:

```json
{
  "name": "Voice AI Bot",
  "description": "Bot demo conectado a Gemini",
  "outgoingUrl": "http://localhost:8080/api/agent-bot-webhook/gemini",
  "botType": "webhook",
  "avatarUrl": null,
  "botConfig": "{\"provider\":\"gemini\",\"model\":\"gemini-2.5-flash\"}"
}
```

Importante: cuando corre con Docker, el `outgoingUrl` se llama desde adentro del contenedor API. Por eso se usa:

```txt
http://localhost:8080/api/agent-bot-webhook/gemini
```

Si corrés el proyecto con `dotnet run` directamente en Windows, usá:

```txt
http://localhost:5114/api/agent-bot-webhook/gemini
```

## 4. Asignar bot a inbox

```http
POST http://localhost:5114/api/inboxes/1/agent-bot
```

Body:

```json
{
  "agentBotId": 1
}
```

## 5. Simular mensaje entrante

```http
POST http://localhost:5114/api/inboxes/1/messages
```

Body:

```json
{
  "conversationId": 100,
  "content": "Hola, necesito ayuda con mi pedido"
}
```

Respuesta esperada:

```json
{
  "success": true,
  "status": "message_saved_and_webhook_dispatched",
  "inboxId": 1,
  "conversationId": 100,
  "incomingMessage": "Hola, necesito ayuda con mi pedido",
  "webhookUrl": "http://localhost:8080/api/agent-bot-webhook/gemini",
  "webhookRawResponse": "{... respuesta de Gemini ...}"
}
```

## 6. Probar webhook directo

```http
POST http://localhost:5114/api/agent-bot-webhook/gemini
```

Body:

```json
{
  "event": "message_created",
  "inbox": {
    "id": 1
  },
  "conversation": {
    "id": 100
  },
  "message": {
    "id": 1,
    "content": "Hola, necesito ayuda con mi pedido",
    "message_type": "incoming"
  },
  "agentBot": {
    "id": 1,
    "name": "Voice AI Bot"
  }
}
```

## Endpoints incluidos

```txt
GET    /
GET    /api/agent-bots
GET    /api/agent-bots/{agentBotId}
POST   /api/agent-bots
PUT    /api/agent-bots/{agentBotId}
DELETE /api/agent-bots/{agentBotId}

GET    /api/inboxes/{inboxId}/agent-bot
POST   /api/inboxes/{inboxId}/agent-bot
DELETE /api/inboxes/{inboxId}/agent-bot

POST   /api/inboxes/{inboxId}/messages
POST   /api/agent-bot-webhook/gemini
```

## Nota sobre base de datos

Este demo usa `EnsureCreated` para crear las tablas automáticamente al iniciar. Para una implementación formal se puede cambiar a migraciones de EF Core después.
