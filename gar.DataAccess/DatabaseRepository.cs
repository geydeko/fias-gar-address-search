using System.Security.Cryptography.X509Certificates;
using Dapper;
using gar.DataAccess;

public class DatabaseRepository(IDbConnectionFactory dbConnectionFactory)
{
    public async Task CreateMainTables(CancellationToken ct)
    {
        const string sql = """
            -- Создаем денормализованную таблицу для поска
            CREATE TABLE IF NOT EXISTS gar.addresses (
                -- Основные идентификаторы
                object_id BIGINT PRIMARY KEY,              -- Уникальный числовой ID объекта в ГАР (OBJECTID)
                object_guid UUID NOT NULL,                 -- Глобальный уникальный идентификатор (OBJECTGUID)
                parent_object_id BIGINT,                   -- ID родительского элемента для навигации вверх

                -- Иерархия и уровни (1 - регион, 5 - город, 8 - улица, 10 - дом и т.д.)
                level SMALLINT NOT NULL,                   -- Уровень адресного объекта (LEVEL)
                region_code VARCHAR(2) NOT NULL,           -- Код региона (например, '77')
                path LTREE,                                -- Путь в иерархии (опционально, требует CREATE EXTENSION ltree) или TEXT

                -- Текстовые представления для поиска и вывода
                full_address TEXT NOT NULL,                -- Полная строка адреса ("г Москва, ул Арбат, д 1")
                full_address_search TEXT NOT NULL,         -- Нормализованная строка в нижнем регистре без лишних знаков для поиска
                short_name VARCHAR(255) NOT NULL,          -- Собственное наименование объекта ("Арбат", "1")
                type_name VARCHAR(50),                     -- Краткий тип объекта ("г", "ул", "д")

                -- Структурированные поля основных уровней (для удобного маппинга в C# модели)
                region_name VARCHAR(150),
                area_name VARCHAR(150),                    -- Муниципальный или административный район
                city_name VARCHAR(150),                    -- Город
                settlement_name VARCHAR(150),              -- Населенный пункт
                street_name VARCHAR(150),                  -- Улица
                house_number VARCHAR(50),                  -- Номер дома (с корпусом/строением)
                apartment_number VARCHAR(50),              -- Номер квартиры/помещения

                -- Параметры объекта (подтягиваются из AS_PARAM)
                postal_code VARCHAR(6),                    -- Почтовый индекс (TYPEID = 5)
                oktmo VARCHAR(11),                         -- Код ОКТМО (TYPEID = 7)
                okato VARCHAR(11),                         -- Код ОКАТО (TYPEID = 6)
                ifns_fl VARCHAR(4),                        -- Код ИФНС ФЛ (TYPEID = 1)
                cadastral_number VARCHAR(100),             -- Кадастровый номер (TYPEID = 8)

                -- Служебные поля актуальности
                is_active BOOLEAN NOT NULL DEFAULT TRUE,   -- Актуальность записи (ISACTIVE = 1)
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS gar.houses (
                objectid        bigint PRIMARY KEY,
                objectguid      uuid NOT NULL,
                parent_objectid bigint NOT NULL, -- Ссылка на objectid улицы / НП в таблице адресов
                housenum        varchar(50),
                addnum1         varchar(50),
                addnum2         varchar(50),
                housetype       smallint,
                addtype1        smallint,
                addtype2        smallint,
                postal_code     varchar(6),      -- Из AS_HOUSES_PARAMS (typeid = 5)
                cadastral_num   varchar(100),    -- Из AS_HOUSES_PARAMS (typeid = 8)
                oktmo           varchar(11),     -- Из AS_MUN_HIERARCHY
                updatedate      date
            );


            CREATE TABLE IF NOT EXISTS gar.params (
                object_id   BIGINT NOT NULL,
                type_id     SMALLINT NOT NULL,
                value       TEXT NOT NULL,
                updated_at  DATE NOT NULL,
                CONSTRAINT pk_gar_params PRIMARY KEY (object_id, type_id)
            );

            COMMENT ON TABLE gar.params IS 'Актуальные параметры адресных объектов и домов ГАР';
            COMMENT ON COLUMN gar.params.object_id IS 'Идентификатор объекта (OBJECTID)';
            COMMENT ON COLUMN gar.params.type_id IS 'Код типа параметра (TYPEID: 5-индекс, 6-ОКАТО, 7-ОКТМО, 8-кадастр, 10-КЛАДР и др.)';
            COMMENT ON COLUMN gar.params.value IS 'Значение параметра';
        """;

        await ExecuteCommand(sql, ct);
    }

    public async Task CreateSchemas(CancellationToken ct = default)
    {
        const string sql = """
            CREATE EXTENSION IF NOT EXISTS ltree;
            CREATE EXTENSION IF NOT EXISTS pg_trgm;

            CREATE SCHEMA IF NOT EXISTS gar_staging;
            CREATE SCHEMA IF NOT EXISTS gar;
            """;
        
        await ExecuteCommand(sql, ct);
    }

    public async Task CreateStagingTables(CancellationToken ct)
    {
        const string sql = """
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
        DROP TABLE IF EXISTS gar_staging.mun_hierarchy;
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
        """;

        await ExecuteCommand(sql, ct);
    }

    public async Task CreateIndexes(CancellationToken ct = default)
    {
        const string sql = """
            -- 1. Уникальный индекс по GUID (для точного поиска по внешним системам и ЕГРЮЛ/ЕГРИП)
            CREATE UNIQUE INDEX IF NOT EXISTS idx_gar_object_guid 
                ON gar.addresses (object_guid);

            -- 2. Триграммный GIN-индекс для мгновенного автодополнения (подсказок) по вхождению подстроки
            -- Работает для запросов вида: WHERE full_address_search ILIKE '%москва арбат 1%'
            CREATE INDEX IF NOT EXISTS idx_gar_full_address_trgm 
                ON gar.addresses USING GIN (full_address_search gin_trgm_ops)
                WHERE is_active = TRUE;

            -- 3. Полнотекстовый GIN-индекс (FTS) с русской морфологией
            -- Отлично подходит для ранжирования результатов при вводе слов в произвольном порядке
            CREATE INDEX IF NOT EXISTS idx_gar_full_address_fts 
                ON gar.addresses USING GIN (to_tsvector('russian', full_address_search))
                WHERE is_active = TRUE;

            -- 4. Составной B-Tree индекс для фильтрации по региону, уровню и префиксу названия
            -- Полезен для каскадных выпадающих списков (сначала выбрали регион -> ищем город -> улицу)
            CREATE INDEX IF NOT EXISTS idx_gar_region_level_name 
                ON gar.addresses (region_code, level, short_name text_pattern_ops)
                WHERE is_active = TRUE;

            -- 5. Индекс по родительскому ID (для быстрой загрузки дочерних элементов: все улицы города, все дома улицы)
            CREATE INDEX IF NOT EXISTS idx_gar_parent_id 
                ON gar.addresses (parent_object_id)
                WHERE is_active = TRUE;

            -- 6. Индекс по почтовому индексу (если нужен поиск/фильтрация по индексу)
            CREATE INDEX IF NOT EXISTS idx_gar_postal_code 
                ON gar.addresses (postal_code)
                WHERE postal_code IS NOT NULL AND is_active = TRUE;

            -- Основной индекс для выборки домов по улице / родительскому объекту
            CREATE INDEX IF NOT EXISTS idx_gar_houses_parent_id ON gar.houses (parent_objectid);

            -- Уникальный индекс для поиска по ФИАС GUID дома
            CREATE UNIQUE INDEX IF NOT EXISTS idx_gar_houses_guid ON gar.houses (objectguid);


            -- Основной индекс (object_id, type_id) уже создан через PRIMARY KEY.
            -- Дополнительный индекс для поиска объекта по значению параметра (например, по кадастровому номеру или индексу):
            CREATE INDEX IF NOT EXISTS idx_gar_params_type_value ON gar.params (type_id, value)
            WHERE type_id IN (5, 8, 10, 11); -- Индексируем только поисковые типы (индекс, кадастр, КЛАДР) для экономии места
        """;
        
        await ExecuteCommand(sql, ct);
    }

    public async Task UpdateStatistics(CancellationToken ct = default)
    {
        const string sql = """
            -- Обновление статистики для планировщика PostgreSQL
            ANALYZE gar.addresses;
            ANALYZE gar.houses;
            ANALYZE gar.params;
        """;

        await ExecuteCommand(sql, ct);
    }

    public async Task TruncateStagingTables(CancellationToken ct)
    {
        const string sql = """
            TRUNCATE gar_staging.adm_hierarchy;
            TRUNCATE gar_staging.mun_hierarchy;
            TRUNCATE gar_staging.params;
            TRUNCATE gar_staging.houses;
            TRUNCATE gar_staging.addr_obj;
        """;

        await ExecuteCommand(sql, ct);
    }

    public async Task UploadAddresses(CancellationToken ct)
    {
        const string sql = """
            ---Заливка из staging
            WITH RECURSIVE address_tree AS (
                -- 1. ЯКОРЬ РЕКУРСИИ: Берем корневые объекты (уровень 1 — Регионы)
                SELECT 
                    ao.objectid AS object_id,
                    ao.objectguid::uuid AS object_guid,
                    NULL::bigint AS parent_object_id,
                    ao.level::smallint AS level,
                    h.regioncode::varchar(2) AS region_code,
                    
                    -- Формируем путь (если используете ltree)
                    ao.objectid::text AS path_str,
                    
                    -- Формируем строку адреса с учетом правил для типа региона:
                    -- Для республик и городов фед. значения тип ставим ПЕРЕД названием ("г Москва", "Респ Татарстан"),
                    -- для областей, краев и прочих — ПОСЛЕ ("Московская обл", "Краснодарский край")
                    CASE 
                        WHEN LOWER(TRIM(ao.typename)) IN ('респ.', 'республика', 'г.', 'город') 
                            THEN TRIM(CONCAT_WS(' ', ao.typename, ao.name))
                        ELSE 
                            TRIM(CONCAT_WS(' ', ao.name, ao.typename))
                    END AS full_address,
                    
                    ao.name AS short_name,
                    ao.typename AS type_name,
                    
                    -- Структурированные поля (приводим region_name к тому же формату, что и full_address)
                    CASE 
                        WHEN LOWER(TRIM(ao.typename)) IN ('респ', 'республика', 'г', 'город') 
                            THEN TRIM(CONCAT_WS(' ', ao.typename, ao.name))
                        ELSE 
                            TRIM(CONCAT_WS(' ', ao.name, ao.typename))
                    END::varchar(150) AS region_name,
                    NULL::varchar(150) AS area_name,
                    NULL::varchar(150) AS city_name,
                    NULL::varchar(150) AS settlement_name,
                    NULL::varchar(150) AS street_name
                FROM gar_staging.addr_obj ao
                JOIN gar_staging.adm_hierarchy h ON h.objectid = ao.objectid
                WHERE ao.level = 1 
                AND (h.parentobjid = 0 OR h.parentobjid IS NULL) 
                AND h.regioncode IS NOT NULL
                -- Рекомендуется также проверять актуальность самого региона, чтобы не тянуть дубли переименованных регионов
                AND ao.isactive = 1 
                AND ao.isactual = 1
                AND h.isactive = 1

                UNION ALL

                -- 2. РЕКУРСИВНЫЙ ШАГ: Спускаемся по иерархии к дочерним объектам
                SELECT 
                    ao.objectid AS object_id,
                    ao.objectguid::uuid AS object_guid,
                    h.parentobjid AS parent_object_id,
                    ao.level::smallint AS level,
                    parent.region_code,
                    
                    parent.path_str || '.' || ao.objectid::text AS path_str,
                    
                    -- Дописываем текущий элемент к полному адресу родителя через запятую
                    parent.full_address || ', ' || TRIM(CONCAT_WS(' ', ao.typename, ao.name)) AS full_address,
                    ao.name AS short_name,
                    ao.typename AS type_name,
                    
                    -- Наследуем или заполняем структурированные поля в зависимости от уровня (LEVEL в ГАР)
                    parent.region_name,
                    CASE WHEN ao.level IN (2, 3) THEN TRIM(CONCAT_WS(' ', ao.typename, ao.name)) ELSE parent.area_name END::varchar(150),
                    CASE WHEN ao.level = 5       THEN TRIM(CONCAT_WS(' ', ao.typename, ao.name)) ELSE parent.city_name END::varchar(150),
                    CASE WHEN ao.level = 6       THEN TRIM(CONCAT_WS(' ', ao.typename, ao.name)) ELSE parent.settlement_name END::varchar(150),
                    CASE WHEN ao.level = 8       THEN TRIM(CONCAT_WS(' ', ao.typename, ao.name)) ELSE parent.street_name END::varchar(150)
                FROM gar_staging.addr_obj ao
                JOIN gar_staging.adm_hierarchy h ON h.objectid = ao.objectid
                JOIN address_tree parent ON h.parentobjid = parent.object_id
                WHERE ao.isactive = 1 
                AND ao.isactual = 1
                AND h.isactive = 1
            )
            -- 3. ВСТАВКА РЕЗУЛЬТАТА В ВИТРИНУ
            INSERT INTO gar.addresses (
                object_id,
                object_guid,
                parent_object_id,
                level,
                region_code,
                path,
                full_address,
                full_address_search,
                short_name,
                type_name,
                region_name,
                area_name,
                city_name,
                settlement_name,
                street_name,
                is_active
            )
            SELECT 
                object_id,
                object_guid,
                parent_object_id,
                level,
                region_code,
                path_str::ltree,
                full_address,
                -- Очищаем поисковую строку: убираем запятые/точки, схлопываем пробелы, переводим в нижний регистр
                LOWER(TRIM(REGEXP_REPLACE(full_address, '[.,]+', ' ', 'g'))),
                short_name,
                type_name,
                region_name,
                area_name,
                city_name,
                settlement_name,
                street_name,
                TRUE
            FROM address_tree
            ON CONFLICT (object_id) DO NOTHING;
        """;

        await ExecuteCommand(sql, ct);
    }

    public async Task UploadHouses(CancellationToken ct)
    {
        const string sql = """        
            INSERT INTO gar.houses (
                objectid, objectguid, parent_objectid,
                housenum, addnum1, addnum2,
                housetype, addtype1, addtype2,
                postal_code, cadastral_num, oktmo, updatedate
            )
            SELECT DISTINCT ON (h.objectid)
                h.objectid,
                h.objectguid,
                ah.parentobjid AS parent_objectid,
                h.housenum,
                h.addnum1,
                h.addnum2,
                h.housetype,
                h.addtype1,
                h.addtype2,
                p_zip.value AS postal_code,
                p_cad.value AS cadastral_num,
                mh.oktmo,
                h.updatedate
            FROM gar_staging.houses h
            JOIN gar_staging.adm_hierarchy ah 
                ON ah.objectid = h.objectid AND ah.isactive = 1
            LEFT JOIN gar_staging.mun_hierarchy mh 
                ON mh.objectid = h.objectid AND mh.isactive = 1
            LEFT JOIN gar_staging.params p_zip 
                ON p_zip.objectid = h.objectid AND p_zip.typeid = 5 AND p_zip.enddate > CURRENT_DATE
            LEFT JOIN gar_staging.params p_cad 
                ON p_cad.objectid = h.objectid AND p_cad.typeid = 8 AND p_cad.enddate > CURRENT_DATE
            WHERE h.isactual = 1 
            AND h.isactive = 1
            AND ah.parentobjid IS NOT NULL
            ORDER BY h.objectid, h.updatedate DESC
            ON CONFLICT (objectid) DO NOTHING;
        """;

        await ExecuteCommand(sql, ct);        
    }

    public async Task UploadParams(CancellationToken ct)
    {
        const string sql = """
        -- 3. Перенос только актуальных параметров из gar_staging.params
            INSERT INTO gar.params (object_id, type_id, value, updated_at)
            SELECT DISTINCT ON (p.objectid, p.typeid)
                p.objectid,
                p.typeid::SMALLINT,
                p.value,
                p.updatedate
            FROM gar_staging.params p
            WHERE p.startdate <= CURRENT_DATE
            AND p.enddate > CURRENT_DATE
            AND p.value IS NOT NULL
            AND p.value <> ''
            ORDER BY p.objectid, p.typeid, p.updatedate DESC, p.changeid DESC;
        """;
        
        await ExecuteCommand(sql, ct);
    }

    public async Task TruncateTables(CancellationToken ct)
    {
        const string sql = """
            DO $$
            DECLARE
                tables_list TEXT;
            BEGIN
                SELECT string_agg(quote_ident(schemaname) || '.' || quote_ident(tablename), ', ')
                INTO tables_list
                FROM pg_tables
                WHERE schemaname = 'gar';

                IF tables_list IS NOT NULL THEN
                    RAISE NOTICE 'Truncating tables: %', tables_list;
                    EXECUTE 'TRUNCATE TABLE ' || tables_list || ' RESTART IDENTITY CASCADE';
                END IF;
            END $$;
        """;

        await ExecuteCommand(sql, ct);
    }

    public async Task DropIndexes(CancellationToken ct)
    {
        const string sql = """
          DO $$
            DECLARE
                r RECORD;
            BEGIN
                FOR r IN
                    SELECT quote_ident(n.nspname) || '.' || quote_ident(i.relname) AS idx_full_name
                    FROM pg_index ix
                    JOIN pg_class i ON i.oid = ix.indexrelid
                    JOIN pg_class t ON t.oid = ix.indrelid
                    JOIN pg_namespace n ON n.oid = t.relnamespace
                    WHERE n.nspname = 'gar'
                    AND NOT ix.indisprimary
                    AND NOT EXISTS (
                        SELECT 1 FROM pg_constraint c WHERE c.conindid = i.oid
                    )
                LOOP
                    RAISE NOTICE 'Dropping index: %', r.idx_full_name;
                    EXECUTE 'DROP INDEX IF EXISTS ' || r.idx_full_name;
                END LOOP;
            END $$;
        """;

        await ExecuteCommand(sql, ct);
    }

    private async Task ExecuteCommand(string sql, CancellationToken ct = default)
    {
        using var connection = await dbConnectionFactory.CreateConnectionAsync(ct);

        var cmd = new CommandDefinition(
            sql,
            cancellationToken: ct);

        await connection.ExecuteAsync(cmd);
    }
}