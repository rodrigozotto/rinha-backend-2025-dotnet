CREATE TABLE IF NOT EXISTS payments (
    correlationid UUID PRIMARY KEY,
    amount DECIMAL(18,2) NOT NULL,
    processor VARCHAR(10), -- Removido o NOT NULL
    requested_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_payments_requested_at ON payments(requested_at);