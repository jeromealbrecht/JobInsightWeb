FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY . .
RUN dotnet restore
RUN dotnet publish JobInsightWeb.csproj -c Release -o out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/out .

RUN apt-get update && apt-get install -y python3 python3-pip

RUN pip3 install spacy --break-system-packages

RUN python3 -m spacy download fr_core_news_sm --break-system-packages

ENTRYPOINT ["dotnet", "JobInsightWeb.dll"]