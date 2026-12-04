-- Marstek Tray site reviews (Cloudflare D1). Apply: npx wrangler d1 execute marstek-reviews --file schema.sql [--local | --remote]
CREATE TABLE IF NOT EXISTS reviews (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  device TEXT NOT NULL,              -- HMAC of the browser's random id (raw id is never stored)
  ip TEXT NOT NULL,                  -- HMAC of the IP address (raw IP is never stored)
  stars INTEGER NOT NULL CHECK (stars BETWEEN 1 AND 5),
  text TEXT NOT NULL,
  name TEXT NOT NULL DEFAULT '',
  lang TEXT NOT NULL DEFAULT 'uk',
  status TEXT NOT NULL DEFAULT 'pending' CHECK (status IN ('pending', 'approved', 'rejected')),
  created INTEGER NOT NULL,          -- unix ms of the first review from this device
  updated INTEGER NOT NULL,          -- unix ms of the last text (a repeat replaces it)
  moderated INTEGER                  -- unix ms of approve / reject
);
CREATE INDEX IF NOT EXISTS reviews_device ON reviews (device);
CREATE INDEX IF NOT EXISTS reviews_ip ON reviews (ip, updated);
CREATE INDEX IF NOT EXISTS reviews_status ON reviews (status, updated);

-- POST attempts per IP (rate limit), old rows are deleted by the worker itself
CREATE TABLE IF NOT EXISTS hits (
  ip TEXT NOT NULL,
  ts INTEGER NOT NULL
);
CREATE INDEX IF NOT EXISTS hits_ip ON hits (ip, ts);
