# AgentBotDemo — Documentación Completa del Proyecto

## ¿Qué hace este proyecto?

**AgentBotDemo** es una API REST construida en ASP.NET Core (.NET 10) que simula el funcionamiento de los **Agent Bots de Chatwoot**. Demuestra cómo bots externos pueden:

1. Registrarse como "Agent Bots" con una URL de webhook propia.
2. Asignarse a "inboxes" (bandejas de mensajes).
3. Recibir eventos via webhook cuando llega un mensaje a un inbox.
4. Responder automáticamente usando Google Gemini como motor de IA.

La idea central es que cuando alguien envía un mensaje a un inbox, la plataforma hace un `HTTP POST` al webhook del bot asignado. El bot procesa el mensaje, llama a Gemini, y devuelve una respuesta. Este proyecto reproduce ese ciclo completo de forma independiente (sin necesitar Chatwoot real).

---

## Stack Tecnológico

| Componente | Tecnología |
|---|---|
| Framework | ASP.NET Core Web API (.NET 10) |
| Base de datos | PostgreSQL 16 (via Entity Framework Core) |
| IA | Google Gemini API (`gemini-2.5-flash`) |
| Contenedores | Docker + Docker Compose |
| Seguridad | HMAC-SHA256 para firmar webhooks |

---

## Estructura de Archivos

```
AgentBot_aplication_test/
├── Controllers/
│   ├── AgentBotsController.cs          # CRUD de bots
│   ├── AgentBotInboxesController.cs    # Asignar bot a inbox
│   ├── MessagesController.cs           # Simular mensaje entrante
│   └── AgentBotWebhookController.cs    # Endpoint que recibe el webhook
├── Data/
│   └── AppDbContext.cs                 # Contexto EF Core + inicialización BD
├── DTOs/                               # Objetos de transferencia de datos
│   ├── AgentBotDto.cs
│   ├── AgentBotInboxDto.cs
│   ├── AgentBotWebhookPayloadDto.cs
│   ├── AssignAgentBotToInboxDto.cs
│   ├── CreateAgentBotDto.cs
│   ├── IncomingMessageDto.cs
│   ├── MessageSimulationResultDto.cs
│   └── UpdateAgentBotDto.cs
├── Entities/                           # Entidades de base de datos
│   ├── AgentBot.cs
│   ├── AgentBotInbox.cs
│   ├── AgentBotFilter.cs
│   └── MessageLog.cs
├── Services/                           # Lógica de negocio
│   ├── AgentBotService.cs              # Gestión de bots
│   ├── AgentBotInboxService.cs         # Gestión de asignaciones
│   ├── MessageSimulationService.cs     # Simular mensaje + despachar webhook
│   ├── AgentBotWebhookService.cs       # Enviar HTTP POST al webhook del bot
│   └── GeminiChatService.cs            # Llamar a la API de Gemini
├── Options/
│   └── GeminiOptions.cs               # Configuración de Gemini
├── Program.cs                          # Entry point + DI + inicialización BD
├── appsettings.json                    # Configuración base
├── appsettings.Development.json        # Configuración de desarrollo
├── .env.example                        # Plantilla de variables de entorno
├── Dockerfile                          # Build multi-etapa
├── docker-compose.yml                  # Orquestación: API + PostgreSQL
├── AgentBotDemo.postman_collection.json # Colección Postman para pruebas
└── Investigacion_API_Bots_Chatwoot.md  # Investigación sobre la API de Chatwoot
```

---

## Base de Datos

### Entidad: `AgentBot`

Representa un bot externo registrado en el sistema.

| Columna | Tipo | Descripción |
|---|---|---|
| `AgentBotId` | int PK | Identificador único |
| `Name` | string (200) | Nombre del bot |
| `Description` | string (1000) | Descripción opcional |
| `OutgoingUrl` | string (2000) | URL del webhook del bot |
| `BotType` | string (50) | Tipo, ej: `"webhook"` |
| `AccessToken` | string (300) | Token generado automáticamente (32 bytes random) |
| `Secret` | string (300) | Secreto HMAC para firmar payloads |
| `AvatarUrl` | string (2000) | URL de avatar (opcional) |
| `BotConfig` | JSONB | Configuración del proveedor (opcional) |
| `IsActive` | bool | Si el bot está activo |
| `CreatedAt` / `UpdatedAt` | DateTime | Auditoría |

### Entidad: `AgentBotInbox`

Relaciona un bot con un inbox (tabla junction).

| Columna | Tipo | Descripción |
|---|---|---|
| `AgentBotInboxId` | int PK | Identificador único |
| `InboxId` | int UNIQUE | ID del inbox (un inbox solo puede tener un bot) |
| `AgentBotId` | int FK | Referencia al bot |

### Entidad: `MessageLog`

Almacena los mensajes entrantes y salientes para auditoría.

| Columna | Tipo | Descripción |
|---|---|---|
| `MessageLogId` | int PK | Identificador único |
| `InboxId` | int | ID del inbox destino |
| `ConversationId` | int | ID de la conversación |
| `Content` | string | Contenido del mensaje |
| `MessageType` | string (50) | `"incoming"` o `"outgoing"` |
| `CreatedAt` | DateTime | Timestamp |

---

## API Endpoints

### Gestión de Bots (`/api/agent-bots`)

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/agent-bots` | Listar todos los bots (con filtros opcionales) |
| `GET` | `/api/agent-bots/{id}` | Obtener bot por ID |
| `POST` | `/api/agent-bots` | Crear nuevo bot |
| `PUT` | `/api/agent-bots/{id}` | Actualizar bot |
| `DELETE` | `/api/agent-bots/{id}` | Borrado lógico (marca `IsActive = false`) |

**Ejemplo — Crear bot:**
```json
POST /api/agent-bots
{
  "name": "Mi Bot de Soporte",
  "description": "Bot que responde con Gemini",
  "outgoingUrl": "http://localhost:8080/api/agent-bot-webhook/gemini",
  "botType": "webhook"
}
```

---

### Asignaciones Inbox-Bot (`/api/inboxes/{inboxId}/agent-bot`)

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/inboxes/{inboxId}/agent-bot` | Obtener bot asignado al inbox |
| `POST` | `/api/inboxes/{inboxId}/agent-bot` | Asignar bot al inbox |
| `DELETE` | `/api/inboxes/{inboxId}/agent-bot` | Desasignar bot del inbox |

**Ejemplo — Asignar bot:**
```json
POST /api/inboxes/1/agent-bot
{ "agentBotId": 1 }
```

---

### Simulación de Mensajes (`/api/inboxes/{inboxId}/messages`)

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/inboxes/{inboxId}/messages` | Simular mensaje entrante → dispara webhook |

**Ejemplo:**
```json
POST /api/inboxes/1/messages
{
  "conversationId": 100,
  "content": "Hola, necesito ayuda con mi pedido"
}
```

---

### Webhook del Bot (`/api/agent-bot-webhook/gemini`)

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/agent-bot-webhook/gemini` | Recibe evento `message_created`, llama a Gemini y responde |

Este endpoint es el `OutgoingUrl` del bot. En producción real, sería el endpoint de un servicio externo.

---

## Flujo Completo de un Mensaje

```
┌─────────────────────────────────────────────────────────────────────┐
│  PASO 1: Simular mensaje entrante                                   │
│  POST /api/inboxes/1/messages                                       │
│  { "content": "Hola, necesito ayuda", "conversationId": 100 }       │
└──────────────────────────┬──────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────────────┐
│  PASO 2: MessageSimulationService                                   │
│  • Guarda el mensaje en MessageLog (tipo: "incoming")               │
│  • Busca si el inbox tiene un bot asignado en AgentBotInboxes       │
│  • Si no hay bot → responde "message_saved_no_agent_bot_assigned"   │
│  • Si el bot está inactivo → responde "agent_bot_inactive"          │
└──────────────────────────┬──────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────────────┐
│  PASO 3: AgentBotWebhookService                                     │
│  • Construye el payload JSON con event="message_created"            │
│  • Genera firma HMAC-SHA256: sha256(secret, "{timestamp}.{body}")   │
│  • Agrega headers: X-Chatwoot-Delivery, X-Chatwoot-Timestamp,       │
│    X-Chatwoot-Signature                                             │
│  • Hace HTTP POST al OutgoingUrl del bot                            │
└──────────────────────────┬──────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────────────┐
│  PASO 4: AgentBotWebhookController recibe el POST                   │
│  • Valida event == "message_created"                                │
│  • Valida message_type == "incoming"                                │
│  • Extrae el contenido del mensaje                                  │
└──────────────────────────┬──────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────────────┐
│  PASO 5: GeminiChatService                                          │
│  • Llama a Google Gemini API con el mensaje del usuario             │
│  • System prompt: "Eres un asistente de soporte. Responde en        │
│    español, claro, breve y útil."                                   │
│  • Temperatura: 0.3, máx 300 tokens                                 │
│  • Extrae texto de candidates[0].content.parts[0].text              │
└──────────────────────────┬──────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────────────┐
│  PASO 6: Resultado final                                            │
│  {                                                                  │
│    "success": true,                                                 │
│    "status": "message_saved_and_webhook_dispatched",                │
│    "inboxId": 1,                                                    │
│    "webhookRawResponse": "{\"success\":true,\"reply\":\"...\"}"     │
│  }                                                                  │
└─────────────────────────────────────────────────────────────────────┘
```

---

## Payload del Webhook

Cuando se despacha el webhook, el body que se envía tiene esta estructura:

```json
{
  "event": "message_created",
  "inbox": { "id": 1 },
  "conversation": { "id": 100 },
  "message": {
    "id": 42,
    "content": "Hola, necesito ayuda",
    "message_type": "incoming"
  },
  "agent_bot": {
    "id": 1,
    "name": "Mi Bot de Soporte"
  }
}
```

**Headers de seguridad enviados:**
```
X-Chatwoot-Delivery: {uuid-único}
X-Chatwoot-Timestamp: {unix-timestamp}
X-Chatwoot-Signature: sha256={hmac-hex}
```

---

## Servicios — Responsabilidades

### `AgentBotService`
- CRUD completo de bots.
- Genera `AccessToken` y `Secret` automáticamente como tokens de 32 bytes aleatorios.
- Validación de URLs y campos requeridos.
- Borrado lógico (`IsActive = false`).

### `AgentBotInboxService`
- Asignar / desasignar bots a inboxes.
- Garantiza que solo un bot por inbox (constraint UNIQUE en `InboxId`).
- Valida que el bot exista y esté activo antes de asignarlo.

### `MessageSimulationService`
- Punto de entrada para el flujo completo.
- Persiste el mensaje entrante.
- Decide si despachar o no el webhook según estado del bot.
- Retorna resultado detallado incluyendo la respuesta raw del webhook.

### `AgentBotWebhookService`
- Envía HTTP POST al `OutgoingUrl` del bot.
- Construye y firma el payload.
- Lanza excepción si la respuesta no es 2xx.

### `GeminiChatService`
- Llama a la API REST de Google Gemini.
- Configurado para responder en español con instrucciones de sistema.
- Parsea la respuesta y retorna el texto generado.

---

## Configuración

### Variables de entorno (`.env`)

```env
GEMINI_API_KEY=tu_api_key_de_google_aqui
GEMINI_MODEL=gemini-2.5-flash
```

### `appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=agentbot_demo;Username=agentbot_user;Password=agentbot_password"
  },
  "Gemini": {
    "BaseUrl": "https://generativelanguage.googleapis.com/",
    "ApiKey": "PUT_YOUR_GEMINI_API_KEY_HERE",
    "Model": "gemini-2.5-flash"
  }
}
```

---

## Docker Compose

El proyecto se ejecuta con dos contenedores:

| Servicio | Imagen | Puerto |
|---|---|---|
| `postgres` | postgres:16 | `5432` |
| `api` | Build desde Dockerfile | `5114` (host) → `8080` (container) |

**Iniciar el proyecto:**
```powershell
docker compose up --build
```

**API disponible en:** `http://localhost:5114`

La base de datos se crea automáticamente al iniciar gracias a `EnsureCreatedAsync()` con reintentos (15 intentos, 2 segundos entre cada uno).

---

## Seguridad

- **Tokens de acceso**: Generados con `RandomNumberGenerator` (32 bytes → base64).
- **Firma HMAC-SHA256**: Cada webhook incluye una firma calculada como `HMAC-SHA256(secret, "{timestamp}.{body}")` en hexadecimal.
- **Headers de seguridad**: Cada entrega de webhook lleva un UUID único, timestamp y firma.
- **Bot activo**: Se valida que el bot esté activo antes de despachar cualquier webhook.

---

## Casos de Respuesta al Simular Mensaje

| Situación | `status` en la respuesta |
|---|---|
| Inbox sin bot asignado | `message_saved_no_agent_bot_assigned` |
| Bot asignado pero inactivo | `message_saved_agent_bot_inactive` |
| Webhook despachado con éxito | `message_saved_and_webhook_dispatched` |
| Error al llamar al webhook | `message_saved_webhook_dispatch_failed` |

---

## Contexto Académico

Este proyecto fue desarrollado para la materia de **Concurrencia** en UNITEC. Demuestra conceptos como:
- Comunicación entre servicios via webhooks (patrón event-driven).
- Registro y enrutamiento dinámico de bots a canales de mensajería.
- Integración con APIs externas de IA (Gemini).
- Arquitectura de capas (Controllers → Services → Repository → DB).
- Seguridad en comunicaciones HTTP (HMAC, tokens).
