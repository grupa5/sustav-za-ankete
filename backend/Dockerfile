FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json StudentSurveys.slnx ./
COPY src/StudentSurveys.Core/StudentSurveys.Core.csproj                     src/StudentSurveys.Core/
COPY src/StudentSuerverys.Application/StudentSuerverys.Application.csproj   src/StudentSuerverys.Application/
COPY src/StudentSurveys.Infrastructure/StudentSurveys.Infrastructure.csproj src/StudentSurveys.Infrastructure/
COPY src/StudentSurveys.Api/StudentSurveys.Api.csproj                       src/StudentSurveys.Api/
RUN dotnet restore src/StudentSurveys.Api/StudentSurveys.Api.csproj

COPY src/ src/
RUN dotnet publish src/StudentSurveys.Api/StudentSurveys.Api.csproj \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "StudentSurveys.Api.dll"]
