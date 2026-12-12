FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Cerberus.sln ./
COPY Cerberus.Web/Cerberus.Web.csproj Cerberus.Web/
COPY MiniHttpServer.Framework/MiniHttpServer.Framework.csproj MiniHttpServer.Framework/
COPY MiniHttpServer.HtmlTemplating/MiniHttpServer.HtmlTemplating.csproj MiniHttpServer.HtmlTemplating/
COPY MiniHttpServer.ORM/MiniHttpServer.ORM.csproj MiniHttpServer.ORM/
RUN dotnet restore Cerberus.Web/Cerberus.Web.csproj

COPY Cerberus.Web/ Cerberus.Web/
COPY MiniHttpServer.Framework/ MiniHttpServer.Framework/
COPY MiniHttpServer.HtmlTemplating/ MiniHttpServer.HtmlTemplating/
COPY MiniHttpServer.ORM/ MiniHttpServer.ORM/
RUN dotnet publish Cerberus.Web/Cerberus.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .

ENV Server__Host=+ \
    Server__Port=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Cerberus.Web.dll"]
