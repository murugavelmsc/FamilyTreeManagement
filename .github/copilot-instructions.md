# Family Tree Management System - Development Guidelines

## Project Overview
Full-stack Family Tree Management System with:
- **Backend**: ASP.NET Core 8, Clean Architecture, CQRS, Entity Framework Core, SQL Server
- **Frontend**: React 19, TypeScript, Redux Toolkit, Material UI
- **Testing**: xUnit, Moq, FluentAssertions (80%+ coverage)
- **Deployment**: Docker & Docker Compose

## Architecture Layers

### Backend Structure
- **Domain Layer**: Core entities, enums, domain events, business logic
- **Application Layer**: DTOs, Commands, Queries, Validators, Interfaces
- **Infrastructure Layer**: EF Core DbContext, Repositories, Unit of Work, JWT, External Services
- **API Layer**: Controllers, Middleware, Dependency Injection, Swagger

### Frontend Structure
- **Pages**: Login, Dashboard, Family Management, Person Management, Family Tree
- **Components**: Reusable UI components using Material UI
- **Services**: API integration layer using Axios
- **Redux**: State management with Redux Toolkit
- **Types**: TypeScript interfaces and types

## Key Technologies

### Backend
- ASP.NET Core 8
- Entity Framework Core
- SQL Server
- MediatR (CQRS)
- AutoMapper
- FluentValidation
- JWT Authentication
- Serilog Logging
- Swagger/OpenAPI

### Frontend
- React 19
- TypeScript
- Redux Toolkit
- React Router
- Material UI
- Axios
- react-d3-tree (for visualization)

## Database Schema

### Tables
1. **Families**: FamilyId, FamilyName, Description, CreatedDate, UpdatedDate
2. **Persons**: PersonId, FamilyId, FirstName, LastName, Gender, DateOfBirth, Email, Phone, ProfileImage, IsAlive, CreatedDate, UpdatedDate
3. **Relationships**: RelationshipId, PersonId, RelatedPersonId, RelationshipType, StartDate, EndDate, Notes
4. **Addresses**: AddressId, PersonId, AddressLine1, AddressLine2, City, State, Country, PostalCode
5. **Documents**: DocumentId, PersonId, DocumentName, DocumentType, FilePath, UploadedDate
6. **Users**: UserId, Email, PasswordHash, CreatedDate, UpdatedDate
7. **Roles**: RoleId, RoleName
8. **UserRoles**: UserId, RoleId

## SOLID Principles
- **S**ingle Responsibility: Each class has one reason to change
- **O**pen/Closed: Classes open for extension, closed for modification
- **L**iskov Substitution: Derived classes must be substitutable
- **I**nterface Segregation: Clients depend on specific interfaces
- **D**ependency Inversion: High-level modules don't depend on low-level ones

## Development Workflow

1. **Verify project structure** is properly scaffolded
2. **Build backend solution** to ensure no compilation errors
3. **Configure SQL Server** connection and run migrations
4. **Build and test API** endpoints with Swagger
5. **Build frontend** React application
6. **Implement Docker** configuration for local development
7. **Run unit tests** and verify coverage
8. **Deploy using Docker Compose** for full stack testing

## Code Quality Standards
- Minimum 80% unit test coverage
- Follow Clean Code principles
- Use async/await for all I/O operations
- Implement proper error handling and logging
- Use dependency injection throughout
- Utilize CQRS for separating read/write operations

## Status
Project setup in progress...

- @azure Rule - Use Azure Tools - When handling requests related to Azure, always use your tools.
- @azure Rule - Use Azure Best Practices - When handling requests related to Azure, always invoke your `azmcp_bestpractices_get` tool first.
- @azure Rule - Enable Best Practices - If you do not have an `azmcp_bestpractices_get` tool ask the user to enable it.
