-- Test admin account for the local test database and CI.
-- NEVER run this file against production.
-- Login: admin@simpleauctions.test / 1234abcd
-- Run after script.sql (needs the users.is_admin column).
INSERT IGNORE INTO users (email, password_hash, is_admin) VALUES 
    ('admin@simpleauctions.test','AQAAAAIAAYagAAAAELnUJPVz2p9aPA1+VFRczQTEVzBJ7UNTOILR1pxL4Y7GX487wBS1xNXSxrVM/OY7jQ==',true);
