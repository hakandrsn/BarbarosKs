using System;
using System.Collections.Generic;
using System.Numerics;

namespace BarbarosKs.Shared.DTOs
{
    #region Ana Mesaj Yapısı ve Tipleri

    /// <summary>
    /// Gerçek zamanlı sunucu ile istemci arasındaki tüm iletişimi sağlayan ana zarf sınıfı.
    /// </summary>
    public class GameMessage
    {
        /// <summary>
        /// Mesajın türünü belirler, böylece alıcı taraf veriyi nasıl işleyeceğini bilir.
        /// </summary>
        public MessageType Type { get; set; }

        /// <summary>
        /// Asıl veriyi içeren, JSON formatında bir string.
        /// </summary>
        public string DataJson { get; set; } = string.Empty;
    }

    /// <summary>
    /// Gerçek zamanlı sunucuda kullanılabilecek tüm mesaj tiplerini tanımlar.
    /// </summary>
    public enum MessageType
    {
        // İstemciden Sunucuya (C2S)
        C2S_JoinGame, // Oyuncu oyuna katılma isteği
        C2S_TransformUpdate, // Oyuncu kendi gemisinin pozisyon/rotasyonunu bildirir
        C2S_PlayerAction, // Oyuncu bir aksiyon (saldırı, yetenek) gerçekleştirme isteği
        C2S_SetDestination, // Smooth movement: Sadece hedef pozisyonu gönder
        C2S_Ping,

        // Sunucudan İstemciye (S2C)
        S2C_WorldState, // Oyuncu katıldığında ona gönderilen mevcut dünya durumu
        S2C_EntitySpawn, // Yeni bir varlık (oyuncu, NPC) dünyaya girdiğinde tüm istemcilere yayınlanır
        S2C_EntityDespawn, // Bir varlık dünyadan ayrıldığında yayınlanır
        S2C_TransformUpdate, // Dünyadaki tüm varlıkların pozisyon/rotasyon güncellemeleri
        S2C_HealthUpdate, // Bir varlığın canı değiştiğinde yayınlanır
        S2C_ActionAcknowledged, // Bir aksiyonun başarıyla gerçekleştirildiğini bildiren yanıt
        S2C_ActionFailed, // Bir aksiyonun neden başarısız olduğunu bildiren yanıt
        S2C_ProjectileSpawn, // Gülle spawn edildiğinde tüm istemcilere gönderilir
        S2C_Pong
    }

    #endregion

    #region Ortak Veri Yapıları

    /// <summary>
    /// Oyun dünyasındaki herhangi bir ağ nesnesini temsil eden genel veri yapısı.
    /// </summary>
    public class WorldEntityData
    {
        /// <summary>
        /// Varlığın benzersiz ID'si (örn: ShipId, NpcId).
        /// </summary>
        public string EntityId { get; set; } = string.Empty;

        /// <summary>
        /// YENİ EKLENDİ: Bu varlığın sahibi olan oyuncunun ID'si.
        /// Eğer varlığın bir sahibi yoksa (örn: genel bir canavar), bu alan null olabilir.
        /// </summary>
        public string? OwnerPlayerId { get; set; }

        /// <summary>
        /// Unity'nin hangi prefab'ı kullanacağını belirten anahtar.
        /// </summary>
        public string PrefabType { get; set; } = string.Empty;

        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }

        /// <summary>
        /// Varlığa özel başlangıç verilerini tutan esnek bir sözlük (örn: Isim, Can, Seviye)
        /// </summary>
        public Dictionary<string, object> Properties { get; set; } = new Dictionary<string, object>();
    }

    #endregion

    #region İstemciden Sunucuya Gönderilen Veriler (C2S Payloads)

    /// <summary>
    /// Bir oyuncunun oyuna katılma isteğiyle gönderdiği veri.
    /// </summary>
    public class C2S_JoinGameData
    {
        /// <summary>
        /// Oyuncunun WebApi'den aldığı ve kimliğini kanıtlayan JWT.
        /// </summary>
        public string AuthToken { get; set; } = string.Empty;

        /// <summary>
        /// Oyuncunun oyuna girmek için seçtiği geminin ID'si.
        /// </summary>
        public Guid SelectedShipId { get; set; }
    }

    /// <summary>
    /// Oyuncunun kendi gemisinin pozisyonunu ve rotasyonunu sunucuya bildirdiği veri.
    /// </summary>
    public class C2S_TransformUpdateData
    {
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public Vector3 Velocity { get; set; }
    }

    /// <summary>
    /// Oyuncunun bir aksiyon (saldırı, yetenek vb.) yapma isteği.
    /// </summary>
    public class C2S_PlayerActionData
    {
        public string ActionType { get; set; } = string.Empty; // "PrimaryAttack", "UseAbility_Heal"

        public string? TargetEntityId { get; set; }

        // Aksiyona özel ek parametreler (örn: kullanılacak gülle tipi)
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
    }

    /// <summary>
    /// SMOOTH MOVEMENT: Oyuncunun tıkladığı hedef pozisyonu (titreme önlemek için sadece destination sync).
    /// </summary>
    public class C2S_SetDestinationData
    {
        public Vector3 TargetPosition { get; set; }
    }

    #endregion

    #region Sunucudan İstemciye Gönderilen Veriler (S2C Payloads)

    /// <summary>
    /// Oyuncu oyuna ilk katıldığında ona gönderilen, dünyadaki tüm varlıkların listesi.
    /// </summary>
    public class S2C_WorldStateData
    {
        public string YourPlayerId { get; set; } = string.Empty;
        public string YourShipId { get; set; } = string.Empty;
        public List<WorldEntityData> Entities { get; set; } = new List<WorldEntityData>();
    }

    /// <summary>
    /// Yeni bir varlık dünyaya girdiğinde tüm istemcilere yayınlanır.
    /// </summary>
    public class S2C_EntitySpawnData
    {
        public WorldEntityData Entity { get; set; } = new WorldEntityData();
    }

    /// <summary>
    /// Bir varlık dünyadan kaldırıldığında tüm istemcilere yayınlanır.
    /// </summary>
    public class S2C_EntityDespawnData
    {
        public string EntityId { get; set; } = string.Empty;
        public string Reason { get; set; } = "Disconnected"; // "Killed", "Disconnected"
    }

    /// <summary>
    /// Dünyadaki varlıkların pozisyonlarını içeren toplu güncelleme paketi.
    /// </summary>
    public class S2C_TransformUpdateData
    {
        // ID -> Pozisyon/Rotasyon şeklinde bir sözlük, tek mesajda çoklu güncelleme için verimlidir.
        public Dictionary<string, TransformData> Transforms { get; set; } = new Dictionary<string, TransformData>();

        public class TransformData
        {
            public Vector3 Position { get; set; }
            public Quaternion Rotation { get; set; }
        }
    }

    /// <summary>
    /// Bir varlığın canının değiştiğini bildiren veri.
    /// </summary>
    public class S2C_HealthUpdateData
    {
        public string EntityId { get; set; } = string.Empty;
        public int CurrentHealth { get; set; }
        public int MaxHealth { get; set; }
        public string? SourceId { get; set; } // Hasarın kaynağı (başka bir oyuncu/NPC)
    }

    /// <summary>
    /// YENİ EKLENDİ: İstemcinin yaptığı bir aksiyonun neden başarısız olduğunu bildirir.
    /// </summary>
    public class S2C_ActionFailedData
    {
        public string ActionType { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty; // "Menzil dışında", "Yeterli Vigor yok"
    }

    /// <summary>
    /// Gülle spawn edildiğinde tüm istemcilere gönderilen veri.
    /// </summary>
    public class S2C_ProjectileSpawnData
    {
        public string ProjectileId { get; set; } = string.Empty; // Benzersiz gülle ID'si
        public string ProjectileType { get; set; } = string.Empty; // Prefab türü (örn: "Cannonball")
        public string ShooterId { get; set; } = string.Empty; // Ateş eden oyuncunun ID'si
        public string TargetId { get; set; } = string.Empty; // Hedef varlığın ID'si
        public Vector3 StartPosition { get; set; }
        public Vector3 TargetPosition { get; set; }
        public int Damage { get; set; }
        public float FlightTime { get; set; } // Gülle'nin uçma süresi
    }

    #endregion
}