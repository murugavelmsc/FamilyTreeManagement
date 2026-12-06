FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["backend/FamilyTree.API/FamilyTree.API.csproj", "backend/FamilyTree.API/"]
COPY ["backend/FamilyTree.Application/FamilyTree.Application.csproj", "backend/FamilyTree.Application/"]
COPY ["backend/FamilyTree.Infrastructure/FamilyTree.Infrastructure.csproj", "backend/FamilyTree.Infrastructure/"]
COPY ["backend/FamilyTree.Domain/FamilyTree.Domain.csproj", "backend/FamilyTree.Domain/"]
RUN dotnet restore "backend/FamilyTree.API/FamilyTree.API.csproj"
COPY . .
RUN dotnet publish "backend/FamilyTree.API/FamilyTree.API.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends fontconfig fonts-noto-core fonts-noto-extra && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FamilyTree.API.dll"]
