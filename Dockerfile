# Этап сборки
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY *.sln .
COPY CustomerOrderApi/*.csproj CustomerOrderApi/
RUN dotnet restore
COPY . .
WORKDIR /src/CustomerOrderApi
RUN dotnet publish -c Release -o /app/publish

# Этап запуска
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Безопасность контейнера: запуск от непривилегированного пользователя app (встроен в образ .NET 8)
USER $APP_UID
EXPOSE 80

ENTRYPOINT ["dotnet", "CustomerOrderApi.dll"]
