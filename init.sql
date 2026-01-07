-- Media Rating Platform (MRP) - Database Schema
-- PostgreSQL 15

-- Drop tables if they exist (for clean re-initialization)
DROP TABLE IF EXISTS favorites CASCADE;
DROP TABLE IF EXISTS ratings CASCADE;
DROP TABLE IF EXISTS media CASCADE;
DROP TABLE IF EXISTS tokens CASCADE;
DROP TABLE IF EXISTS users CASCADE;

-- Users Table
CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(255) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    email VARCHAR(255),
    created_at TIMESTAMP DEFAULT NOW()
);

-- Tokens Table (for Bearer Authentication)
CREATE TABLE tokens (
    value VARCHAR(500) PRIMARY KEY,
    user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    issued_at TIMESTAMP DEFAULT NOW()
);

-- Media Table (Movies & Series)
CREATE TABLE media (
    id SERIAL PRIMARY KEY,
    creator_user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    title VARCHAR(500) NOT NULL,
    description TEXT,
    media_type VARCHAR(50) NOT NULL CHECK (media_type IN ('movie', 'series')),
    release_year INTEGER,
    age_restriction INTEGER CHECK (age_restriction IN (0, 6, 12, 16, 18)),
    genres TEXT[],
    score DOUBLE PRECISION DEFAULT 0.0 CHECK (score >= 0.0 AND score <= 5.0),
    created_at TIMESTAMP DEFAULT NOW()
);

-- Ratings Table (mit LikedBy-Array)
CREATE TABLE ratings (
    id SERIAL PRIMARY KEY,
    media_id INTEGER NOT NULL REFERENCES media(id) ON DELETE CASCADE,
    user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    stars INTEGER NOT NULL CHECK (stars >= 1 AND stars <= 5),
    comment TEXT,
    is_confirmed BOOLEAN DEFAULT FALSE,
    liked_by INTEGER[] DEFAULT '{}',   -- <-- Array mit User-IDs
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP,
    UNIQUE(media_id, user_id)
);

-- Favorites Table (Many-to-Many)
CREATE TABLE favorites (
    user_id INTEGER NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    media_id INTEGER NOT NULL REFERENCES media(id) ON DELETE CASCADE,
    created_at TIMESTAMP DEFAULT NOW(),
    PRIMARY KEY (user_id, media_id)
);

-- Indexes for Performance
CREATE INDEX idx_media_score ON media(score DESC);
CREATE INDEX idx_media_type ON media(media_type);
CREATE INDEX idx_media_creator ON media(creator_user_id);
CREATE INDEX idx_ratings_media ON ratings(media_id);
CREATE INDEX idx_ratings_user ON ratings(user_id);
CREATE INDEX idx_tokens_user ON tokens(user_id);
CREATE INDEX idx_favorites_user ON favorites(user_id);
CREATE INDEX idx_favorites_media ON favorites(media_id);

-- Sample Data (Optional - for testing)
INSERT INTO users (username, password_hash, email) VALUES
    ('admin', '$2a$11$example_hash_for_admin', 'admin@mrp.com'),
    ('testuser', '$2a$11$example_hash_for_testuser', 'test@mrp.com');

INSERT INTO media (creator_user_id, title, description, media_type, release_year, age_restriction, genres, score) VALUES
    (1, 'The Shawshank Redemption', 'Two imprisoned men bond over a number of years...', 'movie', 1994, 12, ARRAY['drama', 'crime'], 4.9),
    (1, 'The Matrix', 'A computer hacker learns from mysterious rebels...', 'movie', 1999, 16, ARRAY['action', 'sci-fi'], 4.8),
    (1, 'Breaking Bad', 'A high school chemistry teacher turned meth producer...', 'series', 2008, 18, ARRAY['drama', 'crime', 'thriller'], 4.9),
    (2, 'Finding Nemo', 'After his son is captured, a clownfish embarks on a journey...', 'movie', 2003, 0, ARRAY['animation', 'family', 'adventure'], 4.5),
    (2, 'Inception', 'A thief who steals corporate secrets through dream-sharing technology...', 'movie', 2010, 12, ARRAY['action', 'sci-fi', 'thriller'], 4.7);

-- Success Message
DO $$
BEGIN
    RAISE NOTICE '? MRP Database Schema initialized successfully!';
    RAISE NOTICE '?? Sample data inserted (5 media, 2 users)';
END $$;