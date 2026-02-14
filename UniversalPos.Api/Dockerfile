FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# මෙතනදී .csproj ෆයිල් ටික විතරක් කොපි කරලා Restore කරනවා
COPY ["src/UniversalPos.Api/UniversalPos.Api.csproj", "src/UniversalPos.Api/"]
COPY ["src/UniversalPos.Application/UniversalPos.Application.csproj", "src/UniversalPos.Application/"]
COPY ["src/UniversalPos.Domain/UniversalPos.Domain.csproj", "src/UniversalPos.Domain/"]
COPY ["src/UniversalPos.Infrastructure/UniversalPos.Infrastructure.csproj", "src/UniversalPos.Infrastructure/"]

RUN dotnet restore "src/UniversalPos.Api/UniversalPos.Api.csproj"
COPY . .
WORKDIR "/src/UniversalPos.Api" 
# ^^^ ඔයාගේ project එක src/src/ පාරේ තියෙනවා නම් විතරක් මේක තියන්න. 
# සාමාන්‍යයෙන් මේක "/src/UniversalPos.Api" වෙන්න ඕනේ.

RUN dotnet build "UniversalPos.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "UniversalPos.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "UniversalPos.Api.dll"]