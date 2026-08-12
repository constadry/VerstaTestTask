FROM node:22.12.0-alpine3.20 AS client-build
WORKDIR /src/src/DeliveryOrders.Web/ClientApp
COPY src/DeliveryOrders.Web/ClientApp/package*.json ./
RUN npm ci
COPY src/DeliveryOrders.Web/ClientApp ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:9.0.201 AS build
WORKDIR /src
COPY DeliveryOrders.sln ./
COPY src/DeliveryOrders.Web/DeliveryOrders.Web.csproj src/DeliveryOrders.Web/
COPY tests/DeliveryOrders.Tests/DeliveryOrders.Tests.csproj tests/DeliveryOrders.Tests/
RUN dotnet restore DeliveryOrders.sln
COPY . ./
COPY --from=client-build /src/src/DeliveryOrders.Web/ClientApp/dist src/DeliveryOrders.Web/wwwroot
RUN dotnet publish src/DeliveryOrders.Web/DeliveryOrders.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0.3 AS final
WORKDIR /app
COPY --from=build /app/publish ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DeliveryOrders.Web.dll"]
