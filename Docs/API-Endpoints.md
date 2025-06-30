# BarbarosKs API Endpoints - Detaylı Referans

## Genel Bilgiler

### Base URL
- **Development**: `https://localhost:7001`
- **Production**: `https://api.barbarosks.com`

### Authentication
Çoğu endpoint JWT Bearer token gerektirir:
```
Authorization: Bearer <your-jwt-token>
```

### Response Format
Tüm API response'ları standart format kullanır:
```json
{
  "success": boolean,
  "data": object | null,
  "message": string,
  "errors": string[],
  "timestamp": "2024-01-01T00:00:00Z"
}
```

## 🔐 Authentication Endpoints

### POST /api/auth/login
Kullanıcı girişi yapar ve JWT token döner.

**Request Body:**
```json
{
  "username": "string",
  "password": "string",
  "rememberMe": boolean
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "refreshToken": "refresh-token-here",
    "expiresAt": "2024-01-01T01:00:00Z",
    "user": {
      "id": "guid",
      "username": "string",
      "email": "string",
      "role": "string"
    }
  },
  "message": "Login successful"
}
```

**Status Codes:**
- `200 OK` - Başarılı giriş
- `400 Bad Request` - Geçersiz input
- `401 Unauthorized` - Yanlış kullanıcı adı/şifre

### POST /api/auth/register
Yeni kullanıcı kaydı oluşturur.

**Request Body:**
```json
{
  "username": "string",
  "email": "string",
  "password": "string",
  "confirmPassword": "string"
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "userId": "guid",
    "username": "string",
    "email": "string"
  },
  "message": "Registration successful"
}
```

### POST /api/auth/refresh
JWT token'ı yeniler.

**Request Body:**
```json
{
  "token": "string",
  "refreshToken": "string"
}
```

### POST /api/auth/logout
Kullanıcı çıkışı yapar ve token'ı geçersiz kılar.

**Headers:** `Authorization: Bearer <token>`

## 👤 User Management Endpoints

### GET /api/users/profile
Mevcut kullanıcının profil bilgilerini getirir.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
  "success": true,
  "data": {
    "id": "guid",
    "username": "string",
    "email": "string",
    "role": "string",
    "createdAt": "2024-01-01T00:00:00Z",
    "lastLoginAt": "2024-01-01T00:00:00Z",
    "isActive": true
  }
}
```

### PUT /api/users/profile
Kullanıcı profil bilgilerini günceller.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "email": "string",
  "currentPassword": "string",
  "newPassword": "string"
}
```

### GET /api/users/{id}
Belirli bir kullanıcının bilgilerini getirir (Admin only).

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
  "success": true,
  "data": {
    "id": "guid",
    "username": "string",
    "email": "string",
    "role": "string",
    "createdAt": "2024-01-01T00:00:00Z",
    "isActive": true
  }
}
```

## 🎮 Player Management Endpoints

### GET /api/players
Kullanıcının oyuncularını listeler.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:**
- `pageNumber` (int, optional): Sayfa numarası (default: 1)
- `pageSize` (int, optional): Sayfa boyutu (default: 10)

**Response:**
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "guid",
        "name": "string",
        "level": 5,
        "experience": 1250,
        "experienceToNextLevel": 750,
        "status": "Active",
        "createdAt": "2024-01-01T00:00:00Z",
        "lastActiveAt": "2024-01-01T12:00:00Z"
      }
    ],
    "totalCount": 1,
    "pageNumber": 1,
    "pageSize": 10,
    "totalPages": 1,
    "hasPreviousPage": false,
    "hasNextPage": false
  }
}
```

### POST /api/players
Yeni oyuncu oluşturur.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "name": "string",
  "startingLevel": 1,
  "description": "string"
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "id": "guid",
    "name": "string",
    "level": 1,
    "experience": 0,
    "status": "Active",
    "createdAt": "2024-01-01T00:00:00Z"
  },
  "message": "Player created successfully"
}
```

### GET /api/players/{id}
Belirli bir oyuncunun detaylı bilgilerini getirir.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
  "success": true,
  "data": {
    "id": "guid",
    "name": "string",
    "level": 5,
    "experience": 1250,
    "status": "Active",
    "createdAt": "2024-01-01T00:00:00Z",
    "ships": [
      {
        "id": "guid",
        "name": "string",
        "type": "Frigate",
        "health": 100,
        "maxHealth": 100,
        "attackPower": 25,
        "defensePower": 15
      }
    ],
    "stats": {
      "totalBattles": 10,
      "battlesWon": 7,
      "battlesLost": 3,
      "winRate": 70.0,
      "totalGold": 5000,
      "questsCompleted": 15
    }
  }
}
```

### PUT /api/players/{id}
Oyuncu bilgilerini günceller.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "name": "string",
  "description": "string"
}
```

### DELETE /api/players/{id}
Oyuncuyu siler.

**Headers:** `Authorization: Bearer <token>`

## 🚢 Ship Management Endpoints

### GET /api/players/{playerId}/ships
Oyuncunun gemilerini listeler.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "id": "guid",
      "name": "string",
      "type": "Frigate",
      "health": 100,
      "maxHealth": 100,
      "attackPower": 25,
      "defensePower": 15,
      "speed": 10,
      "isDestroyed": false,
      "createdAt": "2024-01-01T00:00:00Z"
    }
  ]
}
```

### POST /api/players/{playerId}/ships
Yeni gemi oluşturur.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "name": "string",
  "shipType": 1
}
```

**Ship Types:**
- `0` - Sloop
- `1` - Frigate
- `2` - Galleon
- `3` - Man-of-War
- `4` - Flagship

### GET /api/ships/{id}
Belirli bir geminin detaylı bilgilerini getirir.

**Headers:** `Authorization: Bearer <token>`

### PUT /api/ships/{id}
Gemi bilgilerini günceller.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "name": "string"
}
```

### DELETE /api/ships/{id}
Gemiyi siler.

**Headers:** `Authorization: Bearer <token>`

## ⚔️ Battle System Endpoints

### GET /api/battles
Oyuncunun savaşlarını listeler.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:**
- `status` (string, optional): Savaş durumu (Active, Completed, Cancelled)
- `pageNumber` (int, optional): Sayfa numarası
- `pageSize` (int, optional): Sayfa boyutu

**Response:**
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": "guid",
        "attacker": {
          "id": "guid",
          "name": "string",
          "level": 5
        },
        "defender": {
          "id": "guid",
          "name": "string",
          "level": 4
        },
        "status": "Completed",
        "startedAt": "2024-01-01T10:00:00Z",
        "endedAt": "2024-01-01T10:05:00Z",
        "winner": {
          "id": "guid",
          "name": "string"
        }
      }
    ],
    "totalCount": 10,
    "pageNumber": 1,
    "pageSize": 10
  }
}
```

### POST /api/battles
Yeni savaş başlatır.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "attackerId": "guid",
  "defenderId": "guid",
  "battleType": "Standard"
}
```

### GET /api/battles/{id}
Belirli bir savaşın detaylı bilgilerini getirir.

**Headers:** `Authorization: Bearer <token>`

**Response:**
```json
{
  "success": true,
  "data": {
    "id": "guid",
    "attacker": {
      "id": "guid",
      "name": "string",
      "level": 5,
      "ships": [...]
    },
    "defender": {
      "id": "guid",
      "name": "string",
      "level": 4,
      "ships": [...]
    },
    "status": "Completed",
    "startedAt": "2024-01-01T10:00:00Z",
    "endedAt": "2024-01-01T10:05:00Z",
    "actions": [
      {
        "round": 1,
        "action": "Attack",
        "attacker": "Ship A",
        "target": "Ship B",
        "damage": 25,
        "timestamp": "2024-01-01T10:01:00Z"
      }
    ],
    "result": {
      "winner": "guid",
      "experienceGained": 150,
      "goldGained": 500,
      "itemsGained": []
    }
  }
}
```

## 🏰 Guild System Endpoints

### GET /api/guilds
Tüm guild'leri listeler.

**Query Parameters:**
- `search` (string, optional): Guild adında arama
- `pageNumber` (int, optional): Sayfa numarası
- `pageSize` (int, optional): Sayfa boyutu

### POST /api/guilds
Yeni guild oluşturur.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "name": "string",
  "description": "string",
  "isPublic": true
}
```

### GET /api/guilds/{id}
Belirli bir guild'in detaylı bilgilerini getirir.

### POST /api/guilds/{id}/join
Guild'e katılım talebi gönderir.

**Headers:** `Authorization: Bearer <token>`

### POST /api/guilds/{id}/leave
Guild'den ayrılır.

**Headers:** `Authorization: Bearer <token>`

## 📋 Quest System Endpoints

### GET /api/quests
Mevcut görevleri listeler.

**Headers:** `Authorization: Bearer <token>`

**Query Parameters:**
- `status` (string, optional): Görev durumu (Available, InProgress, Completed)
- `type` (string, optional): Görev türü

### POST /api/quests/{id}/accept
Görevi kabul eder.

**Headers:** `Authorization: Bearer <token>`

### POST /api/quests/{id}/complete
Görevi tamamlar.

**Headers:** `Authorization: Bearer <token>`

### GET /api/players/{playerId}/quests
Oyuncunun görevlerini listeler.

**Headers:** `Authorization: Bearer <token>`

## 💰 Trade System Endpoints

### GET /api/trades
Ticaret tekliflerini listeler.

**Query Parameters:**
- `type` (string, optional): Ticaret türü
- `status` (string, optional): Ticaret durumu

### POST /api/trades
Yeni ticaret teklifi oluşturur.

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "itemId": "guid",
  "quantity": 10,
  "pricePerUnit": 100,
  "tradeType": "Sell"
}
```

### POST /api/trades/{id}/accept
Ticaret teklifini kabul eder.

**Headers:** `Authorization: Bearer <token>`

## 🗺️ Map System Endpoints

### GET /api/maps
Oyun haritalarını listeler.

### GET /api/maps/{id}
Belirli bir haritanın detaylı bilgilerini getirir.

### GET /api/maps/{id}/players
Haritadaki oyuncuları listeler.

**Headers:** `Authorization: Bearer <token>`

## 📊 Statistics Endpoints

### GET /api/statistics/leaderboard
Liderlik tablosunu getirir.

**Query Parameters:**
- `type` (string): Liderlik türü (Level, Battles, Gold)
- `limit` (int, optional): Sonuç limiti (default: 100)

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "rank": 1,
      "player": {
        "id": "guid",
        "name": "string",
        "level": 25
      },
      "value": 25,
      "type": "Level"
    }
  ]
}
```

### GET /api/statistics/server
Sunucu istatistiklerini getirir.

**Response:**
```json
{
  "success": true,
  "data": {
    "totalPlayers": 1500,
    "activePlayers": 250,
    "totalBattles": 5000,
    "activeBattles": 15,
    "totalGuilds": 50,
    "serverUptime": "5.12:30:45"
  }
}
```

## 🔧 Admin Endpoints

### GET /api/admin/users
Tüm kullanıcıları listeler (Admin only).

**Headers:** `Authorization: Bearer <token>`

### PUT /api/admin/users/{id}/role
Kullanıcı rolünü değiştirir (Admin only).

**Headers:** `Authorization: Bearer <token>`

**Request Body:**
```json
{
  "role": "Moderator"
}
```

### GET /api/admin/system/health
Sistem sağlık durumunu kontrol eder.

**Response:**
```json
{
  "success": true,
  "data": {
    "status": "Healthy",
    "database": "Connected",
    "gameServer": "Running",
    "memoryUsage": "45%",
    "cpuUsage": "23%",
    "uptime": "2.15:30:22"
  }
}
```

## 🚨 Error Codes

### HTTP Status Codes
- `200 OK` - Başarılı istek
- `201 Created` - Kaynak başarıyla oluşturuldu
- `400 Bad Request` - Geçersiz istek
- `401 Unauthorized` - Kimlik doğrulama gerekli
- `403 Forbidden` - Yetki yok
- `404 Not Found` - Kaynak bulunamadı
- `409 Conflict` - Çakışma (örn: username zaten var)
- `422 Unprocessable Entity` - Validation hatası
- `500 Internal Server Error` - Sunucu hatası

### Custom Error Codes
```json
{
  "success": false,
  "message": "Validation failed",
  "errors": [
    "Username is required",
    "Password must be at least 8 characters"
  ],
  "errorCode": "VALIDATION_ERROR"
}
```

## 📝 Rate Limiting

### Limits
- **Authentication endpoints**: 5 requests/minute
- **General API**: 100 requests/minute
- **Admin endpoints**: 50 requests/minute

### Headers
Response'larda rate limiting bilgileri:
```
X-RateLimit-Limit: 100
X-RateLimit-Remaining: 95
X-RateLimit-Reset: 1640995200
```

## 🔍 Filtering ve Sorting

### Query Parameters
Çoğu liste endpoint'i şu parametreleri destekler:

```
GET /api/players?pageNumber=1&pageSize=10&sortBy=level&sortDirection=desc&search=player
```

- `pageNumber`: Sayfa numarası
- `pageSize`: Sayfa boyutu (max: 100)
- `sortBy`: Sıralama alanı
- `sortDirection`: `asc` veya `desc`
- `search`: Arama terimi

## 📱 WebSocket Events (Game Server)

Game Server ile real-time iletişim için WebSocket kullanılır:

### Connection
```javascript
const ws = new WebSocket('ws://localhost:8080');
```

### Events
```json
// Player position update
{
  "type": "PlayerPositionUpdate",
  "playerId": "guid",
  "data": {
    "x": 100.5,
    "y": 200.3,
    "mapId": "guid"
  }
}

// Battle started
{
  "type": "BattleStarted",
  "data": {
    "battleId": "guid",
    "attacker": "guid",
    "defender": "guid"
  }
}

// Chat message
{
  "type": "ChatMessage",
  "data": {
    "playerId": "guid",
    "message": "string",
    "channel": "Global"
  }
}
```

## 🧪 Testing

### Postman Collection
API'yi test etmek için Postman collection'ı kullanabilirsiniz:
```bash
# Collection'ı import edin
curl -o BarbarosKs.postman_collection.json https://api.barbarosks.com/postman
```

### Example Requests
```bash
# Login
curl -X POST https://localhost:7001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"testuser","password":"password123"}'

# Get players
curl -X GET https://localhost:7001/api/players \
  -H "Authorization: Bearer <your-token>"

# Create player
curl -X POST https://localhost:7001/api/players \
  -H "Authorization: Bearer <your-token>" \
  -H "Content-Type: application/json" \
  -d '{"name":"MyPlayer","startingLevel":1}'
```

Bu API referansı, BarbarosKs MMO sunucusunun tüm endpoint'lerini kapsamaktadır. Her endpoint için detaylı request/response örnekleri ve error handling bilgileri sağlanmıştır.
