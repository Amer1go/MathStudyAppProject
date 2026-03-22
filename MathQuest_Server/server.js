require('dotenv').config();
const express = require('express');
const mysql = require('mysql2/promise');
const cors = require('cors');
const { parse } = require('dotenv');

const app = express();
app.use(cors());
app.use(express.json());

//Пул соединений с облачной базой данных на Aiven
const pool = mysql.createPool({
  host: process.env.DB_HOST,
  user: process.env.DB_USER,
  password: process.env.DB_PASSWORD,
  port: process.env.DB_PORT,
  database: process.env.DB_NAME,
  waitForConnections: true,
  connectionLimit: 10,
  queueLimit: 0,
  ssl: {
    rejectUnauthorized: false
  }
});


//Маршрут для проверки статуса подключения к базе данных
app.get('/api/status', async (req, res) => {
    try {
        const [rows] = await pool.query('SELECT 1 + 1 AS solution');
        res.json({ 
            status: 'success', 
            message: 'Бекенд успішно підключився до бази на Aiven!',
            testResult: rows[0].solution
        });
    } catch (error) {
        console.error('Помилка підключення:', error);
        res.status(500).json({ status: 'error', message: 'Помилка бази даних' });
    }
});
//Генерація ігрової сессії
app.get('/api/level', async (req, res) => {
    try {
        const levelNum = parseInt(req.query.number) || 1;

        let questionCount = 5;
        let maxDifficulty = 1;

        if (levelNum === 1){
                questionCount = 5;
                maxDifficulty = 1;
        }
        else if (levelNum === 2){
                questionCount = 10;
                maxDifficulty = 2;
        }
        else if (levelNum === 3){
                questionCount = 15;
                maxDifficulty = 3;
        }
        else if (levelNum === 4){
                questionCount = 20;
                maxDifficulty = 4;
        }
        else if (levelNum === 5){
                questionCount = 25;
                maxDifficulty = 5;
        }

        const query = `
            SELECT q.QuestionId, q.TaskText, q.CorrectAnswer, q.WrongAnswers, t.Title AS TopicName, t.DifficultyLevel 
            FROM Questions q 
            JOIN Topics t ON q.TopicId = t.TopicId 
            WHERE t.DifficultyLevel <= ? 
            ORDER BY RAND() 
            LIMIT ?
        `;

        const [questions] = await pool.query(query, [maxDifficulty, questionCount]);

        if (questions.length > 0) {
            res.json({
                status: 'success',
                level: levelNum,
                totalQuestions: questions.length,
                timeLimitPerQuestion: 30, // 30 секунд на кожне питання (для таймера на MAUI)
                questions: questions      // Масив самих завдань
            });
        } else {
            res.json({ status: 'error', message: 'Не знайдено завдань для цього рівня' });
        }
    } catch (error) {
        console.error('Помилка генерації рівня:', error);
        res.status(500).json({ status: 'error', message: 'Помилка сервера при створенні рівня' });
    }
});
app.post('/api/progress', async (req, res) => {
    try{
        const { userId, level, stars } = req.body;
        const [exiting] = await pool.query('SELECT * FROM UserProgress WHERE UserId = ? AND TopicId = ?', [userId, level]);

        if (exiting.length > 0){
            if (stars > exiting[0].StarsEarned){
                await pool.query('UPDATE UserProgress SET StarsEarned = ?, IsCompleted = TRUE WHERE UserId = ? AND TopicId = ?', [stars, userId, level]);
            }
        }
        else
        {
            await pool.query('INSERT INTO UserProgress (UserId, TopicId, StarsEarned, IsCompleted) VALUES (?, ?, ?, TRUE)', [userId, level, stars]);
        }

        res.json({ status: 'success', message: 'Прогрес успішно збережено в хмарі!' });
        } catch (error) {
        console.error('Помилка збереження прогресу:', error);
        res.status(500).json({ status: 'error', message: 'Помилка сервера при збереженні' });
    }
});
app.get('/api/progress/:userId', async (req, res) => {
    try {
        const userId = req.params.userId;
        const [progress] = await pool.query('SELECT TopicId, StarsEarned, IsCompleted FROM UserProgress WHERE UserId = ?', [userId]);
        
        res.json(progress);
    } catch (error) {
        console.error('Помилка отримання прогресу:', error);
        res.status(500).json({ status: 'error', message: 'Помилка сервера' });
    }
});

// ==========================================
// СИСТЕМА АВТОРИЗАЦІЇ
// ==========================================
console.log("==== УВАГА! МАРШРУТ РЕЄСТРАЦІЇ ЗАВАНТАЖЕНО ====");
app.post('/api/register', async (req, res) => {
    try {
        const { username, password } = req.body;

        // Перевіряємо, чи не зайнятий вже такий нікнейм
        const [existing] = await pool.query('SELECT * FROM Users WHERE Username = ?', [username]);
        if (existing.length > 0) {
            return res.status(400).json({ status: 'error', message: 'Цей нікнейм вже зайнятий!' });
        }

        const [result] = await pool.query('INSERT INTO Users (Username, PasswordHash) VALUES (?, ?)', [username, password]);
        
        // Повертаємо ID нового гравця, щоб додаток його запам'ятав
        res.json({ status: 'success', userId: result.insertId, message: 'Реєстрація успішна!' });
        
    } catch (error) {
        console.error('Помилка реєстрації:', error);
        res.status(500).json({ status: 'error', message: 'Помилка сервера' });
    }
});

// 2. Вхід
app.post('/api/login', async (req, res) => {
    try {
        const { username, password } = req.body;

        const [users] = await pool.query('SELECT * FROM Users WHERE Username = ? AND PasswordHash = ?', [username, password]);
        
        if (users.length > 0) {
            res.json({ status: 'success', userId: users[0].UserId, message: 'Вхід успішний!' });
        } else {
            res.status(401).json({ status: 'error', message: 'Неправильний логін або пароль!' });
        }
    } catch (error) {
        console.error('Помилка входу:', error);
        res.status(500).json({ status: 'error', message: 'Помилка сервера' });
    }
});

const PORT = process.env.PORT || 3000;
app.listen(PORT, () => {
    console.log(`Сервер працює на http://localhost:${PORT}`);
});