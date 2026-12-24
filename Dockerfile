# Builds the API only; the client is not part of the image.
# The SDK stage runs on the build machine's architecture and targets the requested platform,
# so an ARM64 image can be built on x64 without emulation.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src

COPY Expense.Logger.Api/Expense.Logger.Api.csproj Expense.Logger.Api/
COPY Expense.Logger.Business/Expense.Logger.Business.csproj Expense.Logger.Business/
COPY Expense.Logger.Data/Expense.Logger.Data.csproj Expense.Logger.Data/
RUN dotnet restore Expense.Logger.Api/Expense.Logger.Api.csproj -a $TARGETARCH -p:IncludeClient=false

COPY . .
RUN dotnet publish Expense.Logger.Api/Expense.Logger.Api.csproj --no-restore -c Release -a $TARGETARCH \
    -p:IncludeClient=false -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Trusts X-Forwarded-* from any sender: only the reverse proxy may be able to reach port 8080.
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Expense.Logger.Api.dll"]
