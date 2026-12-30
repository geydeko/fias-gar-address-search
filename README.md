Сервисы подсказок по адресам в стиле DaData suggestions.
Требуются Postgres 16 и dotnet 10.

# Первоначальная загрузка данных - gar.LoaderApi
 * POST /create
   Создает новые схемы и устанавливает расширения PG
 * POST /initial
   Загружает полный архив gar_xml.zip
   Параметры:
     ```json
      {
        "zipPath": "/home/alexgeydeko/Downloads/gar_xml.zip", 
        "regions": ["77", "50", "02"]
      }
      ```
      zipPath - путь к файлу архива
      regions - список загружаемых регионов или пустой массив если требуется загрузить весь архив (это долгая процедура)
 * POST /index
     По окончанию загрузки создает поисковые индексы

# Сервис поиска gar.SearchApi 
  Пример запроса:
  POST {{gar.SearchApi_HostAddress}}/suggest/
  Content-Type: application/json

  ```json
  {
    "query": "Москва, Тверская 1"
  }
  ```

  Пример ответа:
  ```json
  "suggestions": [
    {
      "value": "г. Москва, ул. 4-я Тверская-Ямская, д. 10",
      "unrestricted_value": "125047, г. Москва, ул. 4-я Тверская-Ямская, д. 10",
      "data": {
        "full_address": "г. Москва, ул. 4-я Тверская-Ямская",
        "postal_code": "125047",
        "country": "Россия",
        "country_iso_code": "RU",
        "region": "г. Москва",

      
        ...
        }
        }]
  ```

# gar.AddressSuggestDemo - маленький одностраничник для тестирования gar.SearchApi
