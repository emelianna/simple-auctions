-- The tables must stay in sync with script.sql.
-- Run with an account that can create database/tables
CREATE DATABASE IF NOT EXISTS simple_auctions_test CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE simple_auctions_test;

CREATE TABLE IF NOT EXISTS users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL,
    is_admin BOOL NOT NULL DEFAULT FALSE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS platforms (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR (100) NOT NULL UNIQUE 
) ENGINE=InnoDB;


CREATE TABLE IF NOT EXISTS auctions (
    id           INT AUTO_INCREMENT PRIMARY KEY,
    platform_id INT NOT NULL,
    name VARCHAR (200) NOT NULL,
    description VARCHAR (2000),
    seller_id    INT NOT NULL,
    start_amount DECIMAL(12,2) NOT NULL DEFAULT 1,
    buy_now      DECIMAL(12,2),
    created_at   DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)) COMMENT 'UTC',
    end_time DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6) + INTERVAL 7 DAY) COMMENT 'UTC',
    status       ENUM('Ongoing', 'Ended', 'Sold', 'Cancelled') NOT NULL DEFAULT 'Ongoing',
    FOREIGN KEY (seller_id) REFERENCES users(id),
    FOREIGN KEY (platform_id) REFERENCES platforms(id),
    CHECK (end_time > created_at),
    CHECK (end_time <= created_at + INTERVAL 7 DAY),
    CHECK (start_amount >= 1),
    CHECK (buy_now IS NULL OR buy_now > 0),
    INDEX idx_status_end_time (status, end_time),
    CHECK (buy_now IS NULL OR buy_now >= start_amount)
) ENGINE=InnoDB;



CREATE TABLE IF NOT EXISTS bids (
    id INT AUTO_INCREMENT PRIMARY KEY,
    amount DECIMAL(12,2) NOT NULL,
    time DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)) COMMENT 'UTC',
    buyer_id INT NOT NULL,
    auction_id INT NOT NULL,
    FOREIGN KEY (buyer_id) REFERENCES users(id),
    FOREIGN KEY (auction_id) REFERENCES auctions(id),
    CHECK (amount > 0),
    INDEX auction_amount (auction_id, amount)
) ENGINE=InnoDB;


-- It creates platforms for our database--
INSERT IGNORE INTO platforms (name) VALUES
    ('PlayStation 2'),
    ('Nintendo Switch'),
    ('Nintendo DS'),
    ('Game Boy'),
    ('PlayStation 4'),
    ('PlayStation'),
    ('Nintendo Switch 2'),
    ('PlayStation 5'),
    ('PlayStation 3'),
    ('Xbox 360');

CREATE EVENT IF NOT EXISTS update_to_sold
ON SCHEDULE EVERY 1 MINUTE
DO
  UPDATE auctions a
  SET a.status = CASE
    WHEN EXISTS (SELECT 1 FROM bids b WHERE b.auction_id = a.id) THEN 'Sold'
    ELSE 'Ended'
  END
  WHERE a.status = 'Ongoing'
    AND a.end_time <= UTC_TIMESTAMP(6);
