FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/backend/FamilyTree.API/FamilyTree.API.csproj", "src/backend/FamilyTree.API/"]
COPY ["src/backend/FamilyTree.Application/FamilyTree.Application.csproj", "src/backend/FamilyTree.Application/"]
COPY ["src/backend/FamilyTree.Infrastructure/FamilyTree.Infrastructure.csproj", "src/backend/FamilyTree.Infrastructure/"]
COPY ["src/backend/FamilyTree.Domain/FamilyTree.Domain.csproj", "src/backend/FamilyTree.Domain/"]
RUN dotnet restore "src/backend/FamilyTree.API/FamilyTree.API.csproj"
COPY . .
RUN dotnet publish "src/backend/FamilyTree.API/FamilyTree.API.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FamilyTree.API.dll"]
