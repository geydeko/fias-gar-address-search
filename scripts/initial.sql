CREATE SCHEMA IF NOT EXISTS gar_staging;

-- 1. Административная иерархия (AS_ADM_HIERARCHY_*.XML)
DROP TABLE IF EXISTS gar_staging.adm_hierarchy;
CREATE UNLOGGED TABLE gar_staging.adm_hierarchy (
    id          bigint,
    objectid    bigint,
    parentobjid bigint,
    changeid    bigint,
    regioncode  varchar(4),
    areacode    varchar(4),
    citycode    varchar(4),
    placecode   varchar(4),
    plancode    varchar(4),
    streetcode  varchar(4),
    previd      bigint,
    nextid      bigint,
    updatedate  date,
    startdate   date,
    enddate     date,
    isactive    smallint,
    path        text
);

-- 2. Муниципальная иерархия (AS_MUN_HIERARCHY_*.XML)
DROP TABLE IF EXISTS gar_staging.mun_hierarchy
CREATE UNLOGGED TABLE gar_staging.mun_hierarchy (
    id          bigint,
    objectid    bigint,
    parentobjid bigint,
    changeid    bigint,
    oktmo       varchar(11),
    previd      bigint,
    nextid      bigint,
    updatedate  date,
    startdate   date,
    enddate     date,
    isactive    smallint,
    path        text
);

-- 3. Дома и строения (AS_HOUSES_*.XML)
DROP TABLE IF EXISTS gar_staging.houses;
CREATE UNLOGGED TABLE gar_staging.houses (
    id          bigint,
    objectid    bigint,
    objectguid  uuid,
    changeid    bigint,
    housenum    varchar(50),
    addnum1     varchar(50),
    addnum2     varchar(50),
    housetype   smallint,
    addtype1    smallint,
    addtype2    smallint,
    opertypeid  smallint,
    previd      bigint,
    nextid      bigint,
    updatedate  date,
    startdate   date,
    enddate     date,
    isactual    smallint,
    isactive    smallint
);

-- 4. Параметры: почтовые индексы, ОКАТО, ОКТМО, кадастр (AS_PARAMS_*.XML)
DROP TABLE IF EXISTS gar_staging.params;
CREATE UNLOGGED TABLE gar_staging.params (
    id          bigint,
    objectid    bigint,
    changeid    bigint,
    changeidend bigint,
    typeid      smallint,
    value       text,
    updatedate  date,
    startdate   date,
    enddate     date
);

DROP TABLE IF EXISTS gar_staging.addr_obj;
CREATE UNLOGGED TABLE gar_staging.addr_obj (
    id          bigint,
    objectid    bigint,
    objectguid  uuid,
    changeid    bigint,
    name        text,
    typename    varchar(50),
    level       smallint,
    opertypeid  smallint,
    previd      bigint,
    nextid      bigint,
    updatedate  date,
    startdate   date,
    enddate     date,
    isactual    smallint,
    isactive    smallint
);