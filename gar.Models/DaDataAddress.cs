namespace gar.Models;

using System.Text.Json.Serialization;


public record DaDataAddress
{
    [JsonPropertyName("full_address")]
    public string? FullAddress { get; set; }

    [JsonPropertyName("postal_code")]
    public string? PostalCode { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("country_iso_code")]
    public string? CountryIsoCode { get; set; }

    [JsonPropertyName("federal_district")]
    public string? FederalDistrict { get; set; }

    // Регион
    [JsonPropertyName("region_fias_id")]
    public string? RegionFiasId { get; set; }

    [JsonPropertyName("region_kladr_id")]
    public string? RegionKladrId { get; set; }

    [JsonPropertyName("region_iso_code")]
    public string? RegionIsoCode { get; set; }

    [JsonPropertyName("region_with_type")]
    public string? RegionWithType { get; set; }

    [JsonPropertyName("region_type")]
    public string? RegionType { get; set; }

    [JsonPropertyName("region_type_full")]
    public string? RegionTypeFull { get; set; }

    [JsonPropertyName("region")]
    public string? Region { get; set; }

    // Район в регионе
    [JsonPropertyName("area_fias_id")]
    public string? AreaFiasId { get; set; }

    [JsonPropertyName("area_kladr_id")]
    public string? AreaKladrId { get; set; }

    [JsonPropertyName("area_with_type")]
    public string? AreaWithType { get; set; }

    [JsonPropertyName("area_type")]
    public string? AreaType { get; set; }

    [JsonPropertyName("area_type_full")]
    public string? AreaTypeFull { get; set; }

    [JsonPropertyName("area")]
    public string? Area { get; set; }

    // Муниципальное поселение (доступно на расширенных тарифах)
    [JsonPropertyName("sub_area_fias_id")]
    public string? SubAreaFiasId { get; set; }

    [JsonPropertyName("sub_area_kladr_id")]
    public string? SubAreaKladrId { get; set; }

    [JsonPropertyName("sub_area_with_type")]
    public string? SubAreaWithType { get; set; }

    [JsonPropertyName("sub_area_type")]
    public string? SubAreaType { get; set; }

    [JsonPropertyName("sub_area_type_full")]
    public string? SubAreaTypeFull { get; set; }

    [JsonPropertyName("sub_area")]
    public string? SubArea { get; set; }

    // Город
    [JsonPropertyName("city_fias_id")]
    public string? CityFiasId { get; set; }

    [JsonPropertyName("city_kladr_id")]
    public string? CityKladrId { get; set; }

    [JsonPropertyName("city_with_type")]
    public string? CityWithType { get; set; }

    [JsonPropertyName("city_type")]
    public string? CityType { get; set; }

    [JsonPropertyName("city_type_full")]
    public string? CityTypeFull { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    // Административный округ (для Москвы и СПб)
    [JsonPropertyName("city_area")]
    public string? CityArea { get; set; }

    // Район города
    [JsonPropertyName("city_district_fias_id")]
    public string? CityDistrictFiasId { get; set; }

    [JsonPropertyName("city_district_kladr_id")]
    public string? CityDistrictKladrId { get; set; }

    [JsonPropertyName("city_district_with_type")]
    public string? CityDistrictWithType { get; set; }

    [JsonPropertyName("city_district_type")]
    public string? CityDistrictType { get; set; }

    [JsonPropertyName("city_district_type_full")]
    public string? CityDistrictTypeFull { get; set; }

    [JsonPropertyName("city_district")]
    public string? CityDistrict { get; set; }

    // Населенный пункт
    [JsonPropertyName("settlement_fias_id")]
    public string? SettlementFiasId { get; set; }

    [JsonPropertyName("settlement_kladr_id")]
    public string? SettlementKladrId { get; set; }

    [JsonPropertyName("settlement_with_type")]
    public string? SettlementWithType { get; set; }

    [JsonPropertyName("settlement_type")]
    public string? SettlementType { get; set; }

    [JsonPropertyName("settlement_type_full")]
    public string? SettlementTypeFull { get; set; }

    [JsonPropertyName("settlement")]
    public string? Settlement { get; set; }

    // Улица
    [JsonPropertyName("street_fias_id")]
    public string? StreetFiasId { get; set; }

    [JsonPropertyName("street_kladr_id")]
    public string? StreetKladrId { get; set; }

    [JsonPropertyName("street_with_type")]
    public string? StreetWithType { get; set; }

    [JsonPropertyName("street_type")]
    public string? StreetType { get; set; }

    [JsonPropertyName("street_type_full")]
    public string? StreetTypeFull { get; set; }

    [JsonPropertyName("street")]
    public string? Street { get; set; }

    // Земельный участок
    [JsonPropertyName("stead_fias_id")]
    public string? SteadFiasId { get; set; }

    [JsonPropertyName("stead_cadnum")]
    public string? SteadCadnum { get; set; }

    [JsonPropertyName("stead_type")]
    public string? SteadType { get; set; }

    [JsonPropertyName("stead_type_full")]
    public string? SteadTypeFull { get; set; }

    [JsonPropertyName("stead")]
    public string? Stead { get; set; }

    // Дом
    [JsonPropertyName("house_fias_id")]
    public string? HouseFiasId { get; set; }

    [JsonPropertyName("house_kladr_id")]
    public string? HouseKladrId { get; set; }

    [JsonPropertyName("house_cadnum")]
    public string? HouseCadnum { get; set; }

    [JsonPropertyName("house_type")]
    public string? HouseType { get; set; }

    [JsonPropertyName("house_type_full")]
    public string? HouseTypeFull { get; set; }

    [JsonPropertyName("house")]
    public string? House { get; set; }

    // Корпус / строение
    [JsonPropertyName("block_type")]
    public string? BlockType { get; set; }

    [JsonPropertyName("block_type_full")]
    public string? BlockTypeFull { get; set; }

    [JsonPropertyName("block")]
    public string? Block { get; set; }

    // Подъезд
    [JsonPropertyName("entrance")]
    public string? Entrance { get; set; }

    // Этаж
    [JsonPropertyName("floor")]
    public string? Floor { get; set; }

    // Квартира / офис
    [JsonPropertyName("flat_fias_id")]
    public string? FlatFiasId { get; set; }

    [JsonPropertyName("flat_cadnum")]
    public string? FlatCadnum { get; set; }

    [JsonPropertyName("flat_type")]
    public string? FlatType { get; set; }

    [JsonPropertyName("flat_type_full")]
    public string? FlatTypeFull { get; set; }

    [JsonPropertyName("flat")]
    public string? Flat { get; set; }

    // Комната
    [JsonPropertyName("room_fias_id")]
    public string? RoomFiasId { get; set; }

    [JsonPropertyName("room_cadnum")]
    public string? RoomCadnum { get; set; }

    [JsonPropertyName("room_type")]
    public string? RoomType { get; set; }

    [JsonPropertyName("room_type_full")]
    public string? RoomTypeFull { get; set; }

    [JsonPropertyName("room")]
    public string? Room { get; set; }

    // Коды и идентификаторы
    [JsonPropertyName("postal_box")]
    public string? PostalBox { get; set; }

    [JsonPropertyName("fias_id")]
    public string? FiasId { get; set; }

    [JsonPropertyName("fias_code")]
    public string? FiasCode { get; set; }

    [JsonPropertyName("fias_level")]
    public string? FiasLevel { get; set; }

    [JsonPropertyName("fias_actuality_state")]
    public string? FiasActualityState { get; set; }

    [JsonPropertyName("kladr_id")]
    public string? KladrId { get; set; }

    [JsonPropertyName("geoname_id")]
    public string? GeonameId { get; set; }

    [JsonPropertyName("capital_marker")]
    public string? CapitalMarker { get; set; }

    [JsonPropertyName("okato")]
    public string? Okato { get; set; }

    [JsonPropertyName("oktmo")]
    public string? Oktmo { get; set; }


    [JsonPropertyName("tax_office")]
    public string? TaxOffice { get; set; }

    [JsonPropertyName("tax_office_legal")]
    public string? TaxOfficeLegal { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }

    // Координаты и геоданные
    [JsonPropertyName("geo_lat")]
    public string? GeoLat { get; set; }

    [JsonPropertyName("geo_lon")]
    public string? GeoLon { get; set; }

    [JsonPropertyName("beltway_hit")]
    public string? BeltwayHit { get; set; }

    [JsonPropertyName("beltway_distance")]
    public string? BeltwayDistance { get; set; }

    [JsonPropertyName("qc_geo")]
    public string? QcGeo { get; set; }

    [JsonPropertyName("qc_complete")]
    public string? QcComplete { get; set; }

    [JsonPropertyName("qc_house")]
    public string? QcHouse { get; set; }

    [JsonPropertyName("qc")]
    public string? Qc { get; set; }

    // Списки и сложные объекты (зависят от тарифа)
    [JsonPropertyName("history_values")]
    public List<string>? HistoryValues { get; set; }

    [JsonPropertyName("metro")]
    public List<DaDataMetroStation>? Metro { get; set; }

    [JsonPropertyName("divisions")]
    public DaDataDivisions? Divisions { get; set; }

}


public class DaDataMetroStation
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("line")]
    public string? Line { get; set; }

    [JsonPropertyName("distance")]
    public double? Distance { get; set; }
}

public class DaDataDivisions
{
    [JsonPropertyName("administrative")]
    public DaDataDivision? Administrative { get; set; }
}

public class DaDataDivision
{
    [JsonPropertyName("area")]
    public DaDataDivisionItem? Area { get; set; }
    [JsonPropertyName("sub_area")]
    public DaDataDivisionItem? SubArea { get; set; }
    [JsonPropertyName("city")]
    public DaDataDivisionItem? City { get; set; }
    [JsonPropertyName("settlement")]
    public DaDataDivisionItem? Settlement { get; set; }
    [JsonPropertyName("city_district")]
    public DaDataDivisionItem? CityDistrict { get; set; }
}

public class DaDataDivisionItem
{
    [JsonPropertyName("fias_id")]
    public string? FiasId { get; set; }
    [JsonPropertyName("kladr_id")]
    public string? KladrId { get; set; }
    [JsonPropertyName("type")]
    public string? Type { get; set; }
    [JsonPropertyName("type_full")]
    public string? TypeFull { get; set; }
    [JsonPropertyName("name")]
    public string? Name { get; set; }
    [JsonPropertyName("name_with_type")]
    public string? NameWithType { get; set; }
}