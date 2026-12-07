-- Run with admin account after test-database.sql
-- Change placeholder password 'byt-till-eget-losenord' before running
CREATE USER IF NOT EXISTS 'auctionuser_test'@'%' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions_test.* TO 'auctionuser_test'@'%';