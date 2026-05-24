# OpenWAMessagesApiNet

Backend API for sending and managing WhatsApp messages through the [OpenWA](https://github.com/rmyndharis/OpenWA) gateway. Built with Clean Architecture on .NET 8.

## Key Features

- Send WhatsApp messages via OpenWA gateway (WhatsApp Web automation)
- JWT-based authentication with role authorization (Admin / Operator / Viewer)
- Multi-database support: SQL Server, MySQL, PostgreSQL, SQLite, MongoDB
- Automatic audit logging via EF Core interceptor
- User management (Admin only)
- Auto-generated Swagger/OpenAPI documentation
- Structured logging with Serilog (console + rolling file)
- Clean Architecture with full separation of concerns

## Technology Stack

| Layer | Technology |
|-------|-----------|
| **Runtime** | .NET 8.0 |
| **Framework** | ASP.NET Core 8.0 Web API |
| **ORM** | Entity Framework Core 8.0.4 |
| **NoSQL** | MongoDB Driver 2.25.0 |
| **Mapping** | AutoMapper 13.0.1 |
| **Validation** | FluentValidation 11.9.0 |
| **Auth** | JWT Bearer + BCrypt.Net-Next |
| **Logging** | Serilog (Console + File) |
| **Docs** | Swashbuckle / Swagger |
| **Testing** | xUnit, Moq, FluentAssertions |

## Project Structure

```
OpenWAMessagesApiNet/
├── OpenWAMessagesApiNet.Api/              # ASP.NET Core Web API (Presentation)
│   ├── Controllers/                       # AuthController, MessagesController, UsersController, AdminController, AuditLogsController
│   ├── Middleware/                         # ExceptionHandlingMiddleware, RequestLoggingMiddleware
│   ├── Program.cs                         # DI registration, middleware pipeline, Swagger, CORS, JWT
│   └── appsettings.json                   # Configuration
├── OpenWAMessagesApiNet.Application/      # Business logic & use cases
│   ├── DTOs/                              # Auth/, Message/, User/, Common/
│   ├── Interfaces/                        # IAuthService, IMessageService, IUserService, IOpenWASessionService
│   ├── Services/                          # MessageService, UserService
│   ├── Validators/                        # FluentValidation validators
│   └── MappingProfile.cs                  # AutoMapper configuration
├── OpenWAMessagesApiNet.Domain/           # Core domain
│   ├── Entities/                          # User, Message, AuditLog
│   ├── Enums/                             # UserRole, MessageStatus, AuditAction
│   ├── Interfaces/                        # IRepository<>, IUnitOfWork, IWhatsAppProvider
│   └── Common/                            # BaseEntity<>, IAuditableEntity
├── OpenWAMessagesApiNet.Infrastructure/   # Data access & external services
│   ├── Persistence/EF/                    # AppDbContext, EFUnitOfWork, Repositories, Seed
│   ├── Persistence/MongoDB/              # MongoDbContext, MongoUnitOfWork, Repositories
│   ├── Auth/                              # AuthService (BCrypt + JWT)
│   ├── Providers/                         # OpenWAWhatsAppProvider, OpenWASessionService
│   └── Audit/                             # AuditInterceptor (EF Core SaveChangesInterceptor)
└── OpenWAMessagesApiNet.UnitTests/        # xUnit unit tests
└── OpenWAMessagesApiNet.IntegrationTests/ # xUnit integration tests with WebApplicationFactory
```

## Database

Supports 5 providers — switch via `DatabaseProvider` in `appsettings.json`:

```json
"DatabaseProvider": "SqlServer"  // or MySql, PostgreSql, SQLite, MongoDB
```

### Entity Model

| Entity | PK | Key Properties |
|--------|----|----------------|
| **User** | Email (string) | Name, PasswordHash, PhoneNumber, Role (Admin/Operator/Viewer), IsActive |
| **Message** | Id (int, auto) | UserId (sender), To (phone/email), Body, Status (Pending/Sent/Failed), SentAt, ErrorMessage |
| **AuditLog** | Id (Guid) | EntityName, EntityId, Action, OldValues, NewValues, ChangedBy, ChangedAt |

## Authentication

- **Registration:** `POST /api/auth/register` — creates a user with role `Operator` (default)
- **Login:** `POST /api/auth/login` — returns a JWT token + user info
- **JWT Configuration:** Secret key, issuer, audience, and expiration (default 8h) configured in `JwtSettings`
- **Role-based authorization:** `[Authorize(Roles = "Admin")]` on protected endpoints

### Default Roles

| Role | Permissions |
|------|------------|
| **Admin** | Full access: manage messages, users, audit logs, QR |
| **Operator** | View their own messages, send messages |
| **Viewer** | View their own messages only |

## API Endpoints

### Auth (`/api/auth`) — Public

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/api/auth/login` | No | Login with email + password |
| POST | `/api/auth/register` | No | Register new user |
| GET | `/api/auth/qr/{sessionId}` | Admin | Get QR image for WhatsApp session linking |

### Messages (`/api/messages`) — Authenticated

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/api/messages` | Admin | List all messages (paginated) |
| GET | `/api/messages/my` | Any | Get current user's messages (by recipient) |
| GET | `/api/messages/{id}` | Any | Get single message (owner or admin) |
| POST | `/api/messages` | Any | Create and send a new message |
| PUT | `/api/messages/{id}/status` | Admin | Update message status |
| DELETE | `/api/messages/{id}` | Admin | Delete a message |

### Users (`/api/users`) — Admin only

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/users` | List all users (paginated) |
| GET | `/api/users/{email}` | Get user by email |
| POST | `/api/users` | Create a new user |
| PUT | `/api/users/{email}` | Update user |
| DELETE | `/api/users/{email}` | Delete a user |

### Audit Logs (`/api/auditlogs`) — Admin only

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/auditlogs` | List all audit logs |
| GET | `/api/auditlogs/{id}` | Get audit log by ID |
| GET | `/api/auditlogs/entity/{entityName}/{entityId}` | Get logs for a specific entity |

### Sending Flow

```
Admin UI → POST /api/messages { to: "user@email.com", body: "Hello" }
   │
   ├─ Resolve email → phone number (lookup in Users table)
   ├─ Create Message entity (Status: Pending)
   ├─ Save to database
   ├─ Call OpenWA gateway → POST /sessions/{id}/messages/send-text
   │    └─ If session expired → auto-delete + recreate session
   ├─ Update Status → Sent / Failed
   └─ Return MessageDto (201 Created)
```

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for OpenWA gateway)
- A SQL Server (or other supported database) — or use SQLite for local development
- [Node.js](https://nodejs.org/) (for the Angular frontend)

### Configuration

1. Clone [OpenWA](https://github.com/rmyndharis/OpenWA) and start it:
   ```bash
   git clone https://github.com/rmyndharis/OpenWA.git
   cd OpenWA
   docker compose up -d
   ```

2. Update `appsettings.json` with your database connection and WhatsApp settings:
   ```json
   "DatabaseProvider": "SQLite",
   "ConnectionStrings": {
     "SQLite": "Data Source=OpenWAMessagesDb.db"
   }
   ```

### Running

**Linux / macOS:**
```bash
./start.sh
```

**Or manually:**
```bash
cd OpenWAMessagesApiNet
dotnet run --project OpenWAMessagesApiNet.Api --urls http://localhost:5035
```

The API will be available at `http://localhost:5035` with Swagger UI at `/swagger`.

### First-Time Setup

1. Register an admin user:
   ```bash
   curl -X POST http://localhost:5035/api/auth/register \
     -H "Content-Type: application/json" \
     -d '{"name":"Admin","email":"admin@mail.com","password":"123456","phoneNumber":"xxxxxxxxx"}'
   ```

2. Open `http://localhost:5035/api/auth/qr/whatsapp-session-test123` in a browser
3. Scan the QR code with WhatsApp (Menu → Linked Devices → Link a Device)
4. Login at the Angular frontend (`http://localhost:4200`) and start sending messages

### Testing

```bash
# Unit tests
dotnet test OpenWAMessagesApiNet.UnitTests

# Integration tests
dotnet test OpenWAMessagesApiNet.IntegrationTests

# All tests
dotnet test
```

## Screenshots

<img src="img/01.png" width="90%" alt="OpenWAMessagesApiNet_01">

---

[DeepWiki moraisLuismNet/OpenWAMessagesApiNet](https://deepwiki.com/moraisLuismNet/OpenWAMessagesApiNet)
