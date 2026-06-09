# Investigación de API para Bots de Chatwoot

## 1. Descripción general

Un **Agent Bot** en Chatwoot es una representación de un bot externo que se conecta a un inbox. Ese bot puede tener lógica propia, reglas de negocio, integración con una base de datos o conexión con una IA externa como Gemini, OpenAI, Claude, Rasa, Dialogflow o Amazon Lex.

La idea principal es que Chatwoot no necesita tener la IA directamente integrada dentro de su código. Chatwoot registra el bot, lo asocia a un inbox y le envía eventos mediante una URL llamada **webhook URL** u **outgoing URL**. El sistema externo recibe esos eventos, procesa el mensaje y luego responde usando la API de Chatwoot.

En el ejercicio de ejemplo `AgentBotDemo`, esta lógica se simula de forma independiente. El demo no llama a una instancia real de Chatwoot, pero replica el flujo principal: crear un bot, guardar su `outgoingUrl`, asignarlo a un inbox, simular un mensaje entrante y enviar un evento `message_created` al webhook del bot.

---

## 2. Crear un Agent Bot en Chatwoot

En Chatwoot, un Agent Bot puede crearse con un endpoint de este estilo:

```http
POST /api/v1/accounts/{account_id}/agent_bots
```

Body de ejemplo:

```json
{
  "name": "Voice AI Bot",
  "description": "Bot de soporte conectado a una IA externa",
  "outgoing_url": "https://mi-backend.com/api/chatwoot/webhook",
  "avatar_url": "https://mi-backend.com/avatar.png",
  "bot_type": 0,
  "bot_config": {
    "provider": "gemini",
    "model": "gemini-2.5-flash"
  }
}
```

También existe una ruta de Platform API:

```http
POST /platform/api/v1/agent_bots
```

En esa versión normalmente también se envía el `account_id` para indicar a qué cuenta pertenece el bot.

### Atributos principales

| Atributo | Función |
|---|---|
| `name` | Nombre visible del bot. |
| `description` | Descripción del propósito del bot. |
| `outgoing_url` | Webhook URL donde Chatwoot enviará los eventos. Es uno de los campos más importantes. |
| `avatar` | Archivo de imagen para el bot, enviado como form-data. |
| `avatar_url` | URL de una imagen para usar como avatar. |
| `bot_type` | Tipo de bot. En la documentación aparece `0` para webhook. |
| `bot_config` | Configuración adicional del bot en formato objeto. Puede guardar proveedor, modelo u opciones internas. |
| `account_id` | ID de la cuenta asociada, especialmente cuando se usa Platform API. |
| `access_token` | Token generado para que el bot pueda autenticarse al usar ciertas APIs. |
| `system_bot` | Indica si es un bot de sistema. |

---

## 3. Relación con el proyecto de ejemplo

El proyecto `AgentBotDemo` no llama directamente a este endpoint real de Chatwoot. En lugar de eso, crea su propio endpoint local:

```http
POST /api/agent-bots
```

Body usado en el demo:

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

La diferencia principal es el formato de nombres:

| Chatwoot real | Proyecto demo |
|---|---|
| `outgoing_url` | `outgoingUrl` |
| `bot_type` | `botType` |
| `avatar_url` | `avatarUrl` |
| `bot_config` | `botConfig` |
| `id` | `agentBotId` |
| `account_id` | No se implementa en el demo |

El demo usa nombres tipo C# y JSON en camelCase, mientras que Chatwoot suele usar snake_case en su API.

---

## 4. Asignar un Agent Bot a un Inbox

Después de crear un Agent Bot, se debe asociar a un inbox. En Chatwoot, esto se hace con un endpoint parecido a:

```http
POST /api/v1/accounts/{account_id}/inboxes/{id}/set_agent_bot
```

Body:

```json
{
  "agent_bot": 1
}
```

Donde:

| Campo | Significado |
|---|---|
| `account_id` | ID de la cuenta en Chatwoot. |
| `id` | ID del inbox. |
| `agent_bot` | ID del Agent Bot que se asignará al inbox. |

Si se quiere quitar el bot de un inbox, la documentación indica que se puede enviar `agent_bot` como `null`.

En el demo, esta operación se simula con:

```http
POST /api/inboxes/{inboxId}/agent-bot
```

Body:

```json
{
  "agentBotId": 1
}
```

Esto guarda una relación entre el inbox y el bot en la tabla `AgentBotInboxes`.

---

## 5. Consultar qué bot tiene asignado un inbox

En Chatwoot existe un endpoint para revisar si un inbox tiene un Agent Bot asociado:

```http
GET /api/v1/accounts/{account_id}/inboxes/{id}/agent_bot
```

En el demo, el equivalente es:

```http
GET /api/inboxes/{inboxId}/agent-bot
```

Este endpoint devuelve la relación entre el inbox y el Agent Bot asignado.

---

## 6. Cómo trabaja el webhook URL

El `outgoing_url` o `webhook URL` es la dirección del servidor externo que recibirá los eventos de Chatwoot.

Ejemplo:

```txt
https://mi-backend.com/api/chatwoot/webhook
```

Cuando entra un mensaje nuevo, Chatwoot manda un `POST` a esa URL con un payload de evento. El bot externo no está dentro de Chatwoot; está fuera y se comunica por HTTP.

En el proyecto demo, el webhook está representado por este endpoint:

```http
POST /api/agent-bot-webhook/gemini
```

Y el `outgoingUrl` que se guarda al crear el bot apunta a ese mismo endpoint:

```txt
http://localhost:8080/api/agent-bot-webhook/gemini
```

La razón por la que en Docker se usa `localhost:8080` dentro del `outgoingUrl` es porque la llamada se hace desde el contenedor de la API hacia el endpoint interno del mismo servicio.

---

## 7. Eventos enviados al bot

Chatwoot puede enviar eventos como:

```txt
widget_triggered
message_created
message_updated
```

El más importante para este ejercicio es:

```txt
message_created
```

Ese evento representa que se creó un nuevo mensaje en una conversación.

Payload simplificado:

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
  "agent_bot": {
    "id": 1,
    "name": "Voice AI Bot"
  }
}
```

En el demo, este payload se arma en `MessageSimulationService`. El servicio guarda primero el mensaje simulado en `MessageLogs`, luego busca si el inbox tiene un bot asignado y finalmente envía el evento al `outgoingUrl` del bot.

---

## 8. Responder mensajes desde el bot

En Chatwoot real, el bot no debería limitarse a devolver texto en la respuesta del webhook. Lo normal es que el bot reciba el evento, procese la información y luego cree un nuevo mensaje en la conversación usando la API de Chatwoot.

Endpoint real para crear un mensaje:

```http
POST /api/v1/accounts/{account_id}/conversations/{conversation_id}/messages
```

Body de ejemplo:

```json
{
  "content": "Hola, soy el bot de soporte. ¿En qué puedo ayudarte?",
  "message_type": "outgoing",
  "private": false,
  "content_type": "text",
  "content_attributes": {}
}
```

Atributos importantes:

| Campo | Función |
|---|---|
| `content` | Texto del mensaje que se enviará a la conversación. |
| `message_type` | Debe ser `outgoing` cuando el bot responde al cliente. |
| `private` | Si es `false`, el cliente puede ver el mensaje. Si es `true`, es una nota interna. |
| `content_type` | Tipo de contenido. Para texto normal se usa `text`. |
| `content_attributes` | Datos adicionales según el tipo de contenido. |

En el demo, esta parte se simplifica: el webhook genera una respuesta con Gemini y la devuelve directamente en Postman. Esto sirve para demostrar la lógica, pero en una integración real con Chatwoot habría que llamar al endpoint de creación de mensajes para que la respuesta aparezca dentro de la conversación.

---

## 9. Seguridad del webhook y firma HMAC-SHA256

Chatwoot firma las solicitudes de webhook para que el servidor receptor pueda verificar que el evento realmente viene de Chatwoot y que el contenido no fue alterado.

Los headers principales son:

```http
X-Chatwoot-Signature: sha256=<firma>
X-Chatwoot-Timestamp: <timestamp>
X-Chatwoot-Delivery: <id-unico-del-evento>
```

La firma se calcula de forma parecida a:

```txt
sha256=HMAC-SHA256(webhook_secret, "{timestamp}.{raw_body}")
```

Esto significa que no es simplemente un ID hasheado. Es una firma generada usando:

```txt
1. El secret del webhook
2. El timestamp
3. El cuerpo original del mensaje
4. El algoritmo HMAC-SHA256
```

En el proyecto de ejemplo, `AgentBotWebhookService` simula esta parte. Cuando envía el webhook, genera:

```txt
X-Chatwoot-Delivery
X-Chatwoot-Timestamp
X-Chatwoot-Signature
```

Sin embargo, el endpoint receptor `AgentBotWebhookController` todavía no valida la firma. Para que el demo sea más parecido a Chatwoot real, se podría agregar validación del HMAC antes de procesar el evento.

## 10. Flujo práctico del demo

### Paso 1: Crear el bot

```http
POST /api/agent-bots
```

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

### Paso 2: Asignar bot al inbox

```http
POST /api/inboxes/1/agent-bot
```

```json
{
  "agentBotId": 1
}
```

### Paso 3: Simular mensaje entrante

```http
POST /api/inboxes/1/messages
```

```json
{
  "conversationId": 100,
  "content": "Hola, necesito ayuda con mi pedido"
}
```

### Paso 4: El sistema manda el webhook

El proyecto toma el `outgoingUrl` del bot asignado y manda un POST al webhook:

```http
POST /api/agent-bot-webhook/gemini
```

### Paso 5: Gemini genera una respuesta

El webhook recibe el evento, toma el contenido del mensaje y lo manda al servicio de Gemini. Luego devuelve una respuesta tipo:

```json
{
  "success": true,
  "provider": "gemini",
  "reply": "Hola, con gusto te ayudo. ¿Me puedes compartir el número de pedido?"
}
```

---

## 11. Referencias consultadas

- Chatwoot Developer Docs. Introduction to Chatwoot APIs.
- Chatwoot Developer Docs. Create an Agent Bot.
- Chatwoot Developer Docs. Account AgentBots - Create an Agent Bot.
- Chatwoot Developer Docs. Add or remove agent bot from inbox.
- Chatwoot Developer Docs. Show Inbox Agent Bot.
- Chatwoot Developer Docs. Create New Message.
- Chatwoot Help Center. How to use Agent bots.
- Chatwoot Help Center. How to use webhooks.