CREATE TABLE IF NOT EXISTS "Users"
(
    "Id" SERIAL PRIMARY KEY,
    "Name" VARCHAR(100) NOT NULL,
    "Email" VARCHAR(255) NOT NULL,
    "Age" INT NOT NULL
);

CREATE TABLE IF NOT EXISTS "Products"
(
    "Id" SERIAL PRIMARY KEY,
    "Name" VARCHAR(100) NOT NULL,
    "Price" NUMERIC(10, 2) NOT NULL
);

INSERT INTO "Users" ("Name", "Email", "Age")
VALUES
    ('Alex', 'alex@example.com', 20),
    ('Maria', 'maria@example.com', 21),
    ('Ivan', 'ivan@example.com', 19);

INSERT INTO "Products" ("Name", "Price")
VALUES
    ('Клавиатура', 2500.00),
    ('Мышь', 990.50);
