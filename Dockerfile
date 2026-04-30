# Image de base avec le SDK .NET
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copie et restauration
COPY . .
RUN dotnet restore
RUN dotnet publish -c Release -o out

# Image finale
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/out .

# Installation de Python et spaCy (Indispensable pour ton parser)
RUN apt-get update && apt-get install -y python3 python3-pip
RUN pip3 install spacy --break-system-packages
RUN python3 -m spacy download fr_core_news_sm

# Lancement de l'app
ENTRYPOINT ["dotnet", "JobInsightWeb.dll"]