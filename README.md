# WalletApi

Backend multi-tenant para plataforma white-label de wallet y expense manager.  
**Stack:** .NET 8 · ASP.NET Core · PostgreSQL · EF Core · JWT · Serilog · Swagger

---

## Arquitectura

```
WalletApi/
├── WalletApi.Domain/          # Entidades, Enums — sin dependencias externas
├── WalletApi.Application/     # Casos de uso, Interfaces, DTOs, Services
├── WalletApi.Infrastructure/  # EF Core, Repositorios, Providers, Seed
└── WalletApi.Api/             # Controllers, Middleware, Program.cs
```

### Multi-tenant
El partner se resuelve por prioridad en cada request:
1. **Header** `x-partner-id`
2. **Query param** `?partnerId=`
3. **Fallback** `default`

### Modos de negocio
| Partner    | Modo  | Descripción |
|------------|-------|-------------|
| `default`  | SAAS  | Dashboard + expense manager, sin movimiento real |
| `partner1` | SAAS  | SAAS con brand personalizado |
| `partner2` | BAAS  | Wallet real vía adapter FakeProvider |

---

## Requisitos

- .NET 8 SDK
- Docker + Docker Compose

---

## Correr en dev (sin Docker)

### 1. Iniciar PostgreSQL

```bash
docker run -d \
  --name walletapi_postgres \
  -e POSTGRES_DB=walletdb_dev \
  -e POSTGRES_USER=walletuser \
  -e POSTGRES_PASSWORD=walletpass \
  -p 5432:5432 \
  postgres:16-alpine
```

### 2. Aplicar migraciones + seed automático

```bash
# Crear primera migración
dotnet ef migrations add InitialCreate \
  --project WalletApi.Infrastructure \
  --startup-project WalletApi.Api

# Aplicar (el seed se ejecuta automáticamente en Development)
dotnet ef database update \
  --project WalletApi.Infrastructure \
  --startup-project WalletApi.Api
```

### 3. Correr la API

```bash
cd WalletApi.Api
dotnet run
# API disponible en: http://localhost:5000
# Swagger:           http://localhost:5000/api/docs
# Health:            http://localhost:5000/api/health
```

---

## Correr con Docker Compose

```bash
# Build + start (API + Postgres)
docker-compose up --build -d

# Ver logs
docker-compose logs -f api

# Detener
docker-compose down

# Detener y borrar volúmenes (reset completo)
docker-compose down -v
```

La API queda disponible en `http://localhost:5000`.  
Swagger en `http://localhost:5000/api/docs`.

---

## Migraciones

```bash
# Agregar migración
./migrate.sh add NombreMigration

# Aplicar
./migrate.sh update

# Listar
./migrate.sh list

# Eliminar última
./migrate.sh remove

# Generar script SQL
./migrate.sh script
```

---

## Usuarios demo (seed automático)

| Email                  | Password    | Role         | Partner   |
|------------------------|-------------|--------------|-----------|
| demo@default.com       | Demo1234!   | EndUser      | default   |
| admin@default.com      | Admin1234!  | PartnerAdmin | default   |
| demo@partner1.com      | Demo1234!   | EndUser      | partner1  |
| admin@partner1.com     | Admin1234!  | PartnerAdmin | partner1  |
| demo@partner2.com      | Demo1234!   | EndUser      | partner2  |

---

## Probar endpoints con curl

### Login
```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -H "x-partner-id: default" \
  -d '{"email":"demo@default.com","password":"Demo1234!"}' | jq
```

### Partner info
```bash
curl http://localhost:5000/api/partner/me \
  -H "x-partner-id: partner1" | jq
```

### Wallet (requiere JWT)
```bash
TOKEN="<paste accessToken here>"

curl http://localhost:5000/api/wallet \
  -H "Authorization: Bearer $TOKEN" \
  -H "x-partner-id: default" | jq
```

### Deposit
```bash
curl -X POST http://localhost:5000/api/wallet/deposit \
  -H "Authorization: Bearer $TOKEN" \
  -H "x-partner-id: default" \
  -H "Content-Type: application/json" \
  -d '{"amount":100,"description":"Test deposit","category":"Income"}' | jq
```

### Withdraw
```bash
curl -X POST http://localhost:5000/api/wallet/withdraw \
  -H "Authorization: Bearer $TOKEN" \
  -H "x-partner-id: default" \
  -H "Content-Type: application/json" \
  -d '{"amount":50,"description":"Coffee","category":"Food"}' | jq
```

### Transactions
```bash
# Últimas 5
curl "http://localhost:5000/api/transactions?limit=5" \
  -H "Authorization: Bearer $TOKEN" \
  -H "x-partner-id: default" | jq

# Con filtros
curl "http://localhost:5000/api/transactions?from=2025-01-01&category=Food" \
  -H "Authorization: Bearer $TOKEN" | jq
```

### Expense summary
```bash
# Mes actual
curl "http://localhost:5000/api/expense/summary" \
  -H "Authorization: Bearer $TOKEN" \
  -H "x-partner-id: default" | jq

# Mes específico
curl "http://localhost:5000/api/expense/summary?month=2025-12" \
  -H "Authorization: Bearer $TOKEN" | jq

# Lista de meses disponibles
curl "http://localhost:5000/api/expense/months" \
  -H "Authorization: Bearer $TOKEN" | jq
```

### Webhook BaaS (partner2 / FakeProvider)
```bash
curl -X POST http://localhost:5000/api/providers/webhooks/fake \
  -H "Content-Type: application/json" \
  -H "x-event-type: transfer.settled" \
  -d '{"transactionId":"some-id","status":"settled","amount":100}' | jq
```

### Refresh token
```bash
curl -X POST http://localhost:5000/api/auth/refresh \
  -H "Content-Type: application/json" \
  -d '{"refreshToken":"<paste refreshToken here>"}' | jq
```

### Health check
```bash
curl http://localhost:5000/api/health | jq
```

---

## Conectar el frontend (Vite + Axios)

### `src/lib/axios.ts`
```typescript
import axios from 'axios';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000/api';

export const api = axios.create({ baseURL: API_BASE });

// ── Interceptor: inyecta partner + JWT ──────────────────
api.interceptors.request.use((config) => {
  // Detectar partner desde la ruta /{partner}/
  const match = window.location.pathname.match(/^\/([^/]+)\//);
  const partnerId = match ? match[1] : 'default';
  config.headers['x-partner-id'] = partnerId;

  const token = localStorage.getItem('accessToken');
  if (token) config.headers['Authorization'] = `Bearer ${token}`;

  return config;
});

// ── Interceptor: refresh automático si 401 ──────────────
api.interceptors.response.use(
  (res) => res,
  async (error) => {
    const original = error.config;
    if (error.response?.status === 401 && !original._retry) {
      original._retry = true;
      try {
        const refreshToken = localStorage.getItem('refreshToken');
        const { data } = await axios.post(`${API_BASE}/auth/refresh`, { refreshToken });
        localStorage.setItem('accessToken', data.accessToken);
        localStorage.setItem('refreshToken', data.refreshToken);
        original.headers['Authorization'] = `Bearer ${data.accessToken}`;
        return api(original);
      } catch {
        localStorage.clear();
        window.location.href = '/login';
      }
    }
    return Promise.reject(error);
  }
);

export default api;
```

### `.env` del frontend
```
VITE_API_BASE_URL=http://localhost:5000/api
```

### Uso en componentes
```typescript
// Wallet card
const { data } = await api.get('/wallet');
// data.balance, data.annualInterestRate, data.computedInterest
// data.lastTransactions[]

// Expense chart
const { data } = await api.get('/expense/summary', { params: { month: '2025-12' } });
// data.income, data.expenses, data.savings
// data.breakdownByCategory[] -> para pie chart
// data.trendLineData[] -> para line/bar chart
// data.recommendations[] -> para cards de recomendaciones

// Login
const { data } = await api.post('/auth/login', { email, password });
localStorage.setItem('accessToken', data.accessToken);
localStorage.setItem('refreshToken', data.refreshToken);
```

---

## Variables de entorno (producción)

| Variable                          | Descripción |
|-----------------------------------|-------------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `Jwt__Key`                        | Secret key >= 32 chars |
| `Jwt__Issuer`                     | Emisor JWT |
| `Jwt__Audience`                   | Audiencia JWT |
| `Cors__AllowedOrigins__0`         | Origen CORS permitido |
| `ASPNETCORE_ENVIRONMENT`          | `Development` / `Production` / `Docker` |

---

## Endpoints de la API

| Método | Ruta | Auth | Descripción |
|--------|------|------|-------------|
| POST | /api/auth/register | — | Registrar usuario |
| POST | /api/auth/login | — | Login → accessToken + refreshToken |
| POST | /api/auth/refresh | — | Renovar accessToken |
| GET | /api/auth/me | JWT | Usuario actual |
| GET | /api/partner/me | — | Info del partner actual |
| PATCH | /api/partners/{id}/theme | JWT PartnerAdmin | Actualizar tema |
| GET | /api/wallet | JWT | Balance + transacciones recientes |
| POST | /api/wallet/deposit | JWT | Depositar fondos |
| POST | /api/wallet/withdraw | JWT | Retirar fondos |
| GET | /api/transactions | JWT | Listar transacciones |
| POST | /api/transactions | JWT PartnerAdmin | Crear transacción manual |
| GET | /api/expense/months | JWT | Meses disponibles |
| GET | /api/expense/summary | JWT | Resumen mensual + charts |
| POST | /api/expense/import/csv | JWT | Importar CSV (stub) |
| POST | /api/providers/webhooks/{provider} | — | Webhooks BaaS |
| GET | /api/health | — | Health check |
| GET | /api/docs | — | Swagger UI |

---

## Agregar un nuevo proveedor BaaS

1. Crear clase en `WalletApi.Infrastructure/Providers/`:
```csharp
public class SilaProviderAdapter : IPaymentsProviderAdapter
{
    public ProviderType ProviderType => ProviderType.Sila;
    // Implementar métodos con el SDK de Sila
}
```

2. Registrar en `Program.cs`:
```csharp
builder.Services.AddScoped<IPaymentsProviderAdapter, SilaProviderAdapter>();
```

3. Enviar webhooks a: `POST /api/providers/webhooks/sila`

---

## Licencia

MIT
