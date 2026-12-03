CREATE TABLE IF NOT EXISTS {table}
(
    timestamp   DateTime64(3, 'UTC'),
    run_id      UInt64,
    level       LowCardinality(String),
    category    LowCardinality(String),
    event_id    Int32,
    template    LowCardinality(String),
    message     String,
    properties  Map(LowCardinality(String), String),
    exception   String
)
    ENGINE = MergeTree
PARTITION BY toDate(timestamp)
ORDER BY (run_id, category, level, timestamp)
TTL toDateTime(timestamp) + INTERVAL 30 DAY;
