# 🔍 Dynamic Query & PredicateBuilder (.NET / C#)

[![.NET](https://img.shields.io/badge/.NET-6.0%20%7C%207.0%20%7C%208.0%2B-512BD4?logo=dotnet&logoColor=white)](#)
[![C#](https://img.shields.io/badge/C%23-10.0%20%7C%2011.0%20%7C%2012.0-239120?logo=c-sharp&logoColor=white)](#)
[![Architecture](https://img.shields.io/badge/Architecture-Clean%20%2F%20N--Tier-blue)](#)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Type Safety](https://img.shields.io/badge/Type%20Safety-100%25%20Compile--Time-success)](#)

> **C# ve .NET ekosisteminde LINQ Expression Tree yapılarını kullanarak veritabanı veya koleksiyon sorgularını dinamik, tip-güvenli (type-safe) ve yüksek performanslı şekilde filtrelemeyi sağlayan mimari şablon.**
>
> *An architectural pattern in C# and .NET for composing dynamic, type-safe, and high-performance queries using LINQ Expression Trees.*

---

## 🌐 Dil Seçimi / Language Selection

* [🇹🇷 **Türkçe Dokümantasyon**](#-türkçe)
  * [Genel Bakış](#-genel-bakış)
  * [Mimari ve Katmanlı Yapı](#-mimari-ve-katmanlı-yapı)
  * [Derinlemesine İnceleme: `PredicateBuilder` ve Expression Tree](#-derinlemesine-inceleme-predicatebuilder-ve-expression-tree)
  * [Uçtan Uca Çalışma Akışı](#-uçtan-uca-çalışma-akışı)
  * [Kod Örnekleri ve Kullanım Senaryoları](#-kod-örnekleri-ve-kullanım-senaryoları)
  * [REST API Uç Noktası ve Durum Kodları](#-rest-api-uç-noktası-ve-durum-kodları)
  * [Geleneksel Yöntemlerle Karşılaştırma](#-geleneksel-yöntemlerle-karşılaştırma)
  * [Performans ve En İyi Pratikler](#-performans-ve-en-iyi-pratikler)
* [🇬🇧 **English Documentation**](#-english)
  * [Overview](#-overview)
  * [Architecture & Layered Design](#-architecture--layered-design)
  * [Deep Dive: `PredicateBuilder` & Expression Trees](#-deep-dive-predicatebuilder--expression-trees)
  * [End-to-End Execution Flow](#-end-to-end-execution-flow)
  * [Code Examples & Use Cases](#-code-examples--use-cases)
  * [REST API Reference & Status Codes](#-rest-api-reference--status-codes)
  * [Comparison Matrix](#-comparison-matrix)
  * [Performance & Best Practices](#-performance--best-practices)

---

<a name="türkçe"></a>
## 🇹🇷 Türkçe

### 📋 Genel Bakış

Kurumsal uygulamalarda kullanıcıların birden çok filtre kriteri (örn. ID, dosya adı, URL, oluşturan kullanıcı, tarih aralığı, durum vb.) seçerek arama yapması sık karşılaşılan bir gereksinimdir. Geleneksel yaklaşımlarda bu durum çoğunlukla şu sorunlara yol açar:

1. **Çoklu `if-else` Blokları ve Spagetti Kod:** Her parametre için veritabanı sorgusunu manuel dallandırmak kodun okunabilirliğini ve bakımını zorlaştırır.
2. **SQL Injection ve Çalışma Zamanı Hataları:** String tabanlı dinamik SQL veya Dynamic LINQ kütüphaneleri derleme zamanı tip kontrolünden (compile-time type safety) yoksundur; yazım hataları ancak çalışma zamanında fark edilir.
3. **Lambda Parametre Uyuşmazlığı (Parameter Mismatch):** İki farklı lambda ifadesi (`x => x.A` ve `x => x.B`) birleştirilmek istendiğinde, görünürde aynı isimli olsalar bile bellekte iki farklı `ParameterExpression` nesnesi oluşur. LINQ to Entities (EF Core) bu durumu çözümleyemez ve `The parameter 'x' was not bound in the specified LINQ to Entities query provider` hatası fırlatır.

Bu proje; **Core**, **Business** ve **WebAPI** katmanları üzerinden, `PredicateBuilder` ve `ParameterRebinder` (`ExpressionVisitor`) mekanizmasıyla bu sorunları kökten çözen profesyonel ve tip-güvenli bir çözüm sunar.

---

### 🏗 Mimari ve Katmanlı Yapı

Proje, Sorumlulukların Ayrılığı (Separation of Concerns) ve Temiz Mimari (Clean Architecture) ilkelerine uygun 3 temel bileşenden oluşmaktadır:

```
Dynamic-Query/
│
├── 📁 Core / DynamicQuery
│   └── 📄 PredicateBuilder.cs    # Generic Expression Tree birleştirici & ParameterRebinder
│
├── 📁 Business / Managers
│   └── 📄 ImageManager.cs         # İş mantığı ve dinamik predicate inşası (IImageService)
│
└── 📁 WebAPI / Controllers
    └── 📄 ImagesController.cs      # HTTP POST /api/images/search uç noktası ve hata yönetimi
```

#### Katman Sorumlulukları

| Katman | Dosya | Sorumluluk |
|---|---|---|
| **Core** | `PredicateBuilder.cs` | İş mantığından ve veritabanı sağlayıcısından bağımsız, `Expression<Func<T, bool>>` ifadelerini `AND`, `OR`, `NOT` mantığıyla güvenle birleştiren generic altyapı sınıfı. |
| **Business** | `ImageManager.cs` | `ImageFilterRequestDto` içerisindeki dolu alanları tespit edip dinamik predicate'i oluşturan, veritabanından filtrelenen kayıtları çekip AutoMapper ile `ImageResponseDto`'ya haritalayan servis katmanı. |
| **WebAPI** | `ImagesController.cs` | HTTP isteklerini karşılayan, model validasyonunu (`ModelState.IsValid`) denetleyen, arama sonucuna göre uygun HTTP durum kodlarını (`200`, `204`, `404`, `400`, `500`) dönen Controller. |

---

### 🔬 Derinlemesine İnceleme: `PredicateBuilder` ve Expression Tree

#### 1. `Func<T, bool>` ile `Expression<Func<T, bool>>` Arasındaki Kritik Fark

* **`Func<T, bool>`**: Bellekte derlenmiş bir CIL kod bloğudur (delegate). Yalnızca RAM üzerindeki koleksiyonlarda (LINQ to Objects) çalışır; veritabanı motoruna iletilemez ve SQL sorgusuna dönüştürülemez.
* **`Expression<Func<T, bool>>`**: Kodun veri olarak temsil edildiği bir veri yapısıdır (**Expression Tree / İfade Ağacı**). Entity Framework Core bu ağacı parse eder ve veritabanına doğrudan SQL `WHERE ... AND ...` şartı olarak gönderir. Filtreleme veritabanında gerçekleşir (Server-side evaluation), RAM'e gereksiz veri çekilmez.

#### 2. Parametre Yeniden Eşleme Sorunu ve `ParameterRebinder`

İki bağımsız lambda ifadesini birleştirmeyi denediğinizde:

```csharp
Expression<Func<Image, bool>> expr1 = x => x.FileName.Contains("avatar");
Expression<Func<Image, bool>> expr2 = y => y.CreatedBy == "admin";
```

Doğrudan `Expression.AndAlso(expr1.Body, expr2.Body)` çağrılırsa oluşturulan lambda ifadesi iki farklı parametre referansı (`x` ve `y`) içerir. Ancak nihai ifadenin sadece tek bir parametre listesi `[x]` vardır. EF Core `y` parametresinin nereden geldiğini bilemez ve hata verir.

`PredicateBuilder`, bu problemi çözmek için dahili bir **`ParameterRebinder` (`ExpressionVisitor`)** sınıfı barındırır:

```csharp
private class ParameterRebinder : ExpressionVisitor
{
    private readonly Dictionary<ParameterExpression, ParameterExpression> _map;

    private ParameterRebinder(Dictionary<ParameterExpression, ParameterExpression> map)
    {
        _map = map ?? new Dictionary<ParameterExpression, ParameterExpression>();
    }

    public static Expression ReplaceParameters(
        Dictionary<ParameterExpression, ParameterExpression> map,
        Expression exp)
    {
        return new ParameterRebinder(map).Visit(exp);
    }

    protected override Expression VisitParameter(ParameterExpression node)
    {
        if (_map.TryGetValue(node, out var replacement))
        {
            node = replacement;
        }

        return base.VisitParameter(node);
    }
}
```

1. İkinci ifadenin parametreleri ile birinci ifadenin parametreleri eşleştirilir (`Dictionary<ParameterExpression, ParameterExpression>`).
2. `ParameterRebinder`, ikinci ifadenin ifade ağacını baştan sona dolaşarak (`Visit`) tüm parametre düğümlerini birinci ifadenin parametresiyle değiştirir.
3. Parametreleri eşitlenen iki ifade gövdesi `Expression.AndAlso` veya `Expression.OrElse` ile güvenle birleştirilir.

#### 3. Matematiksel Mantık ve Birim Elemanlar

Boolean cebirinde:
* **AND İşlemi:** $P \land True \equiv P$. Bu nedenle dinamik `AND` zincirleri başlatılırken `PredicateBuilder.True<T>()` kullanılır (`param => true`).
* **OR İşlemi:** $P \lor False \equiv P$. Bu nedenle dinamik `OR` zincirleri başlatılırken `PredicateBuilder.False<T>()` kullanılır (`param => false`).

---

### 🔄 Uçtan Uca Çalışma Akışı

Aşağıdaki diyagram bir arama isteğinin istemciden veritabanına ve geri dönüşüne kadar olan yaşam döngüsünü göstermektedir:

```mermaid
sequenceDiagram
    autonumber
    actor Client as 🌐 İstemci (Client / Frontend)
    participant Controller as 🎮 ImagesController (WebAPI)
    participant Service as 💼 ImageManager (Business)
    participant PB as ⚙️ PredicateBuilder (Core)
    participant DAO as 🗄️ IImageDao / EF Core (Data Access)
    participant DB as 🗃️ Veritabanı (SQL Server/PostgreSQL)

    Client->>Controller: POST /api/images/search (ImageFilterRequestDto JSON)
    activate Controller
    
    alt Model Doğrulaması Başarısız
        Controller-->>Client: 400 Bad Request (ApiResponseDto.Fail)
    end

    Controller->>Service: GetTextAsync(filter)
    activate Service

    Service->>PB: True<Image>()
    activate PB
    PB-->>Service: param => true
    deactivate PB

    opt filter.Id is not null
        Service->>PB: predicate.And(x => x.Id == filter.Id)
    end
    opt filter.FileName is not empty
        Service->>PB: predicate.And(x => x.FileName.Contains(filter.FileName))
    end
    opt filter.Url is not empty
        Service->>PB: predicate.And(x => x.Url.Contains(filter.Url))
    end
    opt filter.CreatedBy is not empty
        Service->>PB: predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy))
    end

    Service->>DAO: GetTextAsync(predicate)
    activate DAO
    DAO->>DB: SELECT ... WHERE (FileName LIKE '%...%') AND (CreatedBy LIKE '%...%')
    DB-->>DAO: Tablo Kayıtları (List<Image>)
    DAO-->>Service: List<Image>
    deactivate DAO

    Service->>Service: AutoMapper: List<Image> -> List<ImageResponseDto>
    Service-->>Controller: List<ImageResponseDto>
    deactivate Service

    alt Spesifik ID arandı fakat bulunamadı
        Controller-->>Client: 404 Not Found
    else Genel filtrede sonuç boş döndü
        Controller-->>Client: 204 No Content
    else Kayıtlar bulundu
        Controller-->>Client: 200 OK (ApiResponseDto.Ok(data))
    end
    deactivate Controller
```

---

### 💻 Kod Örnekleri ve Kullanım Senaryoları

#### Senaryo 1: Temel `AND` Dinamik Filtreleme (`ImageManager.cs`)

İstemciden yalnızca dolu gelen filtre alanları dinamik olarak sorguya dahil edilir:

```csharp
public async Task<List<ImageResponseDto>> GetTextAsync(ImageFilterRequestDto filter)
{
    // 1. Başlangıçta her zaman true dönen predicate oluştur
    var predicate = PredicateBuilder.True<Image>();

    // 2. Dolu olan alanları AND ile zincirle
    if (filter.Id is not null)
        predicate = predicate.And(x => x.Id == filter.Id.Value);

    if (!string.IsNullOrEmpty(filter.FileName))
        predicate = predicate.And(x => x.FileName.Contains(filter.FileName));

    if (!string.IsNullOrEmpty(filter.Url))
        predicate = predicate.And(x => x.Url.Contains(filter.Url));

    if (!string.IsNullOrEmpty(filter.CreatedBy))
        predicate = predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy));

    // 3. Veritabanına saf Expression olarak ilet
    var searchResult = await _imageDao.GetTextAsync(predicate);

    // 4. DTO'ya map et ve dön
    return _mapper.Map<List<ImageResponseDto>>(searchResult);
}
```

#### Senaryo 2: Dinamik `OR` Filtreleme (Çoklu Anahtar Kelime / Tag Araması)

Kullanıcının girdiği anahtar kelimelerden herhangi birini içeren resimleri aramak için:

```csharp
var tags = new List<string> { "doğa", "manzara", "deniz" };

// OR zincirleri 'False' ile başlatılır
var tagPredicate = PredicateBuilder.False<Image>();

foreach (var tag in tags)
{
    string currentTag = tag; // Closure güvenliği
    tagPredicate = tagPredicate.Or(x => x.FileName.Contains(currentTag));
}

// SQL: WHERE (FileName LIKE '%doğa%' OR FileName LIKE '%manzara%' OR FileName LIKE '%deniz%')
var results = await _imageDao.GetTextAsync(tagPredicate);
```

#### Senaryo 3: Karmaşık İç İçe Filtreler: `(A AND B) AND (C OR D)`

```csharp
// Ana kriterler (AND)
var mainPredicate = PredicateBuilder.True<Image>();
mainPredicate = mainPredicate.And(x => x.CreatedBy == "admin");

// Alt kriterler (OR)
var extensionPredicate = PredicateBuilder.False<Image>();
extensionPredicate = extensionPredicate.Or(x => x.FileName.EndsWith(".png"));
extensionPredicate = extensionPredicate.Or(x => x.FileName.EndsWith(".jpg"));

// İki grubu AND ile birleştir
var finalPredicate = mainPredicate.And(extensionPredicate);

// SQL: WHERE (CreatedBy = 'admin') AND (FileName LIKE '%.png' OR FileName LIKE '%.jpg')
```

#### Senaryo 4: Veri Erişim Katmanı (Repository / DAO) Entegrasyonu

`IImageDao` arayüzünün Entity Framework Core ile uygulanışı:

```csharp
public interface IImageDao
{
    Task<List<Image>> GetTextAsync(Expression<Func<Image, bool>> predicate);
}

public class ImageDao : IImageDao
{
    private readonly AppDbContext _context;

    public ImageDao(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Image>> GetTextAsync(Expression<Func<Image, bool>> predicate)
    {
        return await _context.Images
            .AsNoTracking()
            .Where(predicate)
            .ToListAsync();
    }
}
```

---

### 📡 REST API Uç Noktası ve Durum Kodları

#### Uç Nokta Bilgisi
* **Method:** `POST`
* **URL:** `/api/images/search`
* **Content-Type:** `application/json`

#### İstek Gövdesi (Request Body)
Tüm alanlar opsiyoneldir (isteğe bağlıdır). Sadece filtrelenmek istenen alanlar gönderilir:

```json
{
  "id": 15,
  "fileName": "avatar.png",
  "url": "https://cdn.example.com",
  "createdBy": "admin"
}
```

#### HTTP Yanıt Senaryoları ve Durum Kodları

| Durum Kodu | Durum | Senaryo / Koşul | Örnek Yanıt |
|---|---|---|---|
| **`200 OK`** | Başarılı | Filtreye uyan en az bir kayıt bulundu. | Standart `ApiResponseDto` içerisinde liste döner. |
| **`204 No Content`** | İçerik Yok | `Id` belirtilmeden genel filtreleme yapıldı ancak kriterlere uyan veri bulunamadı. | Boş yanıt gövdesi. |
| **`404 Not Found`** | Bulunamadı | Belirli bir `Id` (`filter.Id.HasValue`) arandı ancak veritabanında karşılığı bulunamadı. | `{"isSuccess": false, "message": "Image not found"}` |
| **`400 Bad Request`** | Geçersiz İstek | Gönderilen model doğrulama kurallarını geçemedi (`!ModelState.IsValid`). | `{"isSuccess": false, "message": "Invalid filter data"}` |
| **`500 Internal Server Error`** | Sunucu Hatası | Beklenmeyen bir istisna meydana geldi. | `{"isSuccess": false, "message": "Unexpected error: ..."}` |

#### Örnek Başarılı Yanıt (`200 OK`)

```json
{
  "isSuccess": true,
  "data": [
    {
      "id": 15,
      "fileName": "avatar.png",
      "url": "https://cdn.example.com/images/avatar.png",
      "createdBy": "admin"
    }
  ],
  "message": null
}
```

#### Örnek cURL Çağrısı

```bash
curl -X POST "https://localhost:7001/api/images/search" \
     -H "Content-Type: application/json" \
     -d '{
           "fileName": "profile",
           "createdBy": "kerem"
         }'
```

---

### 📊 Geleneksel Yöntemlerle Karşılaştırma

| Kriter | `PredicateBuilder` (Bu Proje) | Klasik `IQueryable.Where()` Zinciri | Dynamic LINQ (String-Based) | Raw SQL / Dapper String Concatenation |
|---|---|---|---|---|
| **Tip Güvenliği (Compile-time)** | ✔️ Tam tip-güvenli | ✔️ Tam tip-güvenli | ❌ Çalışma zamanında patlayabilir | ❌ Tip kontrolü yok |
| **Dinamik `OR` Desteği** | ✔️ Çok kolay (`predicate.Or(...)`) | ❌ Çok zor / İmkânsız | ✔️ Mümkün | ✔️ Mümkün |
| **Repository Katmanına Ayrıştırma** | ✔️ Tek bir `Expression` olarak geçer | ⚠️ `IQueryable` sızdırmak gerekir | ❌ String bağımlılığı | ❌ String bağımlılığı |
| **SQL Injection Güvenliği** | ✔️ %100 Güvenli (EF Core parametrizasyonu) | ✔️ %100 Güvenli | ⚠️ Dikkat gerektirir | ❌ Çok yüksek risk |
| **Bakım Kolaylığı (Refactoring)** | ✔️ C# rename/refactor destekler | ✔️ Destekler | ❌ String içini araçlar göremez | ❌ String içini araçlar göremez |

---

### ⚡ Performans ve En İyi Pratikler

> [!TIP]
> **AsNoTracking Kullanımı:** Yalnızca okuma (arama/filtreleme) amacıyla yapılan sorgularda Entity Framework Core Change Tracker mekanizmasını devre dışı bırakmak için `.AsNoTracking()` kullanın. Bu, bellek tüketimini azaltır ve sorgu hızını önemli ölçüde artırır.

> [!NOTE]
> **Büyük/Küçük Harf Duyarlılığı (Collation):** `string.Contains` ifadesi SQL Server'da `LIKE '%aranan%'` ifadesine çevrilir. Veritabanınızın harf duyarlılığı (Case Insensitivity - CI) varsayılan olarak korunur. PostgreSQL kullanıyorsanız `EF.Functions.ILike` tercih edilebilir.

> [!IMPORTANT]
> **Closure Değişkenlerine Dikkat:** Döngü içinde predicate oluştururken (`foreach`), döngü değişkenini yerel bir değişkene kopyalayın (`string currentVal = item;`). Aksi takdirde C# closure mekanizması nedeniyle tüm filtreler döngünün son elemanını referans alabilir.

---

<a name="english"></a>
## 🇬🇧 English

### 📋 Overview

In enterprise software development, providing dynamic search screens where users can filter entities across numerous optional parameters (e.g., ID, filename, URL, creator, date ranges, status) is a routine requirement. Traditional implementations frequently suffer from:

1. **Spaghetti `if-else` Chains:** Manually branching queries for every single property severely hurts code readability and maintainability.
2. **SQL Injection & Runtime Failures:** String-based dynamic SQL builders and Dynamic LINQ strings lack compile-time validation; syntax errors or renamed properties trigger crashes only at runtime.
3. **The Parameter Mismatch Dilemma:** Combining two independently declared lambda expressions (`x => x.A` and `x => x.B`) fails because they reference distinct `ParameterExpression` instances in memory. When passed to Entity Framework Core, it throws: `The parameter 'x' was not bound in the specified LINQ to Entities query provider`.

This project delivers an enterprise-grade architectural blueprint across **Core**, **Business**, and **WebAPI** layers, resolving parameter binding issues cleanly via `PredicateBuilder` and `ParameterRebinder` (`ExpressionVisitor`).

---

### 🏗 Architecture & Layered Design

The solution follows Clean Architecture and Separation of Concerns principles across 3 core layers:

```
Dynamic-Query/
│
├── 📁 Core / DynamicQuery
│   └── 📄 PredicateBuilder.cs    # Generic Expression Tree combiner & ParameterRebinder
│
├── 📁 Business / Managers
│   └── 📄 ImageManager.cs         # Service layer composing dynamic predicates (IImageService)
│
└── 📁 WebAPI / Controllers
    └── 📄 ImagesController.cs      # HTTP POST /api/images/search endpoint & error handling
```

#### Component Responsibilities

| Layer | File | Primary Responsibility |
|---|---|---|
| **Core** | `PredicateBuilder.cs` | Framework-agnostic generic utility for safely chaining `Expression<Func<T, bool>>` instances using `And`, `Or`, and `Not` logical operations. |
| **Business** | `ImageManager.cs` | Evaluates provided fields in `ImageFilterRequestDto`, dynamically composes the predicate, delegates execution to `IImageDao`, and maps domain entities to `ImageResponseDto` via AutoMapper. |
| **WebAPI** | `ImagesController.cs` | Handles incoming HTTP requests, validates model state (`ModelState.IsValid`), and returns semantic HTTP status codes (`200`, `204`, `404`, `400`, `500`). |

---

### 🔬 Deep Dive: `PredicateBuilder` & Expression Trees

#### 1. `Func<T, bool>` vs `Expression<Func<T, bool>>`

* **`Func<T, bool>`**: A compiled Common Intermediate Language (CIL) delegate. It executes strictly in-memory over loaded collections (LINQ to Objects). It cannot be inspected or translated into SQL by ORMs.
* **`Expression<Func<T, bool>>`**: An abstract syntax tree representing code (**Expression Tree**). Entity Framework Core parses this tree and translates it directly into native database queries (`WHERE ... AND ...`). Filtering is executed server-side in the database engine, avoiding costly memory overloads.

#### 2. The Parameter Binding Dilemma & `ParameterRebinder`

When attempting to combine two expressions:

```csharp
Expression<Func<Image, bool>> expr1 = x => x.FileName.Contains("avatar");
Expression<Func<Image, bool>> expr2 = y => y.CreatedBy == "admin";
```

Calling `Expression.AndAlso(expr1.Body, expr2.Body)` yields a body referencing two distinct parameters (`x` and `y`). However, the resulting lambda only specifies one parameter `[x]`. EF Core cannot resolve `y` and throws an unhandled exception.

`PredicateBuilder` overcomes this by incorporating a private **`ParameterRebinder` (`ExpressionVisitor`)**:

```csharp
private class ParameterRebinder : ExpressionVisitor
{
    private readonly Dictionary<ParameterExpression, ParameterExpression> _map;

    private ParameterRebinder(Dictionary<ParameterExpression, ParameterExpression> map)
    {
        _map = map ?? new Dictionary<ParameterExpression, ParameterExpression>();
    }

    public static Expression ReplaceParameters(
        Dictionary<ParameterExpression, ParameterExpression> map,
        Expression exp)
    {
        return new ParameterRebinder(map).Visit(exp);
    }

    protected override Expression VisitParameter(ParameterExpression node)
    {
        if (_map.TryGetValue(node, out var replacement))
        {
            node = replacement;
        }

        return base.VisitParameter(node);
    }
}
```

1. It maps parameter instances of the second expression to the first expression (`Dictionary<ParameterExpression, ParameterExpression>`).
2. `ParameterRebinder` traverses the second expression tree and replaces all references to the second parameter with the first parameter.
3. The unified expression bodies are safely merged via `Expression.AndAlso` or `Expression.OrElse`.

#### 3. Mathematical Foundations & Identity Elements

In Boolean algebra:
* **AND Operation:** $P \land True \equiv P$. Dynamic `AND` chains must be seeded with `PredicateBuilder.True<T>()` (`param => true`).
* **OR Operation:** $P \lor False \equiv P$. Dynamic `OR` chains must be seeded with `PredicateBuilder.False<T>()` (`param => false`).

---

### 🔄 End-to-End Execution Flow

```mermaid
sequenceDiagram
    autonumber
    actor Client as 🌐 Client / Frontend
    participant Controller as 🎮 ImagesController (WebAPI)
    participant Service as 💼 ImageManager (Business)
    participant PB as ⚙️ PredicateBuilder (Core)
    participant DAO as 🗄️ IImageDao / EF Core (Data Access)
    participant DB as 🗃️ Database (SQL Engine)

    Client->>Controller: POST /api/images/search (ImageFilterRequestDto JSON)
    activate Controller
    
    alt Model Validation Failed
        Controller-->>Client: 400 Bad Request (ApiResponseDto.Fail)
    end

    Controller->>Service: GetTextAsync(filter)
    activate Service

    Service->>PB: True<Image>()
    activate PB
    PB-->>Service: param => true
    deactivate PB

    opt filter.Id is not null
        Service->>PB: predicate.And(x => x.Id == filter.Id)
    end
    opt filter.FileName is not empty
        Service->>PB: predicate.And(x => x.FileName.Contains(filter.FileName))
    end
    opt filter.Url is not empty
        Service->>PB: predicate.And(x => x.Url.Contains(filter.Url))
    end
    opt filter.CreatedBy is not empty
        Service->>PB: predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy))
    end

    Service->>DAO: GetTextAsync(predicate)
    activate DAO
    DAO->>DB: SELECT ... WHERE (FileName LIKE '%...%') AND (CreatedBy LIKE '%...%')
    DB-->>DAO: Table Records (List<Image>)
    DAO-->>Service: List<Image>
    deactivate DAO

    Service->>Service: AutoMapper: List<Image> -> List<ImageResponseDto>
    Service-->>Controller: List<ImageResponseDto>
    deactivate Service

    alt Specific ID queried but record not found
        Controller-->>Client: 404 Not Found
    else General query returned 0 records
        Controller-->>Client: 204 No Content
    else Records found
        Controller-->>Client: 200 OK (ApiResponseDto.Ok(data))
    end
    deactivate Controller
```

---

### 💻 Code Examples & Use Cases

#### Scenario 1: Basic `AND` Dynamic Filtering (`ImageManager.cs`)

Only populated filter fields are dynamically included in the query:

```csharp
public async Task<List<ImageResponseDto>> GetTextAsync(ImageFilterRequestDto filter)
{
    // 1. Initialize predicate with identity element (True)
    var predicate = PredicateBuilder.True<Image>();

    // 2. Conditionally chain active filters using AND
    if (filter.Id is not null)
        predicate = predicate.And(x => x.Id == filter.Id.Value);

    if (!string.IsNullOrEmpty(filter.FileName))
        predicate = predicate.And(x => x.FileName.Contains(filter.FileName));

    if (!string.IsNullOrEmpty(filter.Url))
        predicate = predicate.And(x => x.Url.Contains(filter.Url));

    if (!string.IsNullOrEmpty(filter.CreatedBy))
        predicate = predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy));

    // 3. Delegate execution to repository with pure Expression
    var searchResult = await _imageDao.GetTextAsync(predicate);

    // 4. Map entities to response DTOs
    return _mapper.Map<List<ImageResponseDto>>(searchResult);
}
```

#### Scenario 2: Dynamic `OR` Filtering (Multi-Tag Search)

To match images containing any of the supplied keywords:

```csharp
var tags = new List<string> { "nature", "mountain", "ocean" };

// Seed OR expressions with 'False'
var tagPredicate = PredicateBuilder.False<Image>();

foreach (var tag in tags)
{
    string currentTag = tag; // Closure capture safety
    tagPredicate = tagPredicate.Or(x => x.FileName.Contains(currentTag));
}

// SQL: WHERE (FileName LIKE '%nature%' OR FileName LIKE '%mountain%' OR FileName LIKE '%ocean%')
var results = await _imageDao.GetTextAsync(tagPredicate);
```

#### Scenario 3: Complex Nested Expressions: `(A AND B) AND (C OR D)`

```csharp
// Outer criteria (AND)
var mainPredicate = PredicateBuilder.True<Image>();
mainPredicate = mainPredicate.And(x => x.CreatedBy == "admin");

// Inner criteria (OR)
var extensionPredicate = PredicateBuilder.False<Image>();
extensionPredicate = extensionPredicate.Or(x => x.FileName.EndsWith(".png"));
extensionPredicate = extensionPredicate.Or(x => x.FileName.EndsWith(".jpg"));

// Merge both groups
var finalPredicate = mainPredicate.And(extensionPredicate);

// SQL: WHERE (CreatedBy = 'admin') AND (FileName LIKE '%.png' OR FileName LIKE '%.jpg')
```

#### Scenario 4: Repository / DAO Integration Pattern

Entity Framework Core implementation of `IImageDao`:

```csharp
public interface IImageDao
{
    Task<List<Image>> GetTextAsync(Expression<Func<Image, bool>> predicate);
}

public class ImageDao : IImageDao
{
    private readonly AppDbContext _context;

    public ImageDao(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Image>> GetTextAsync(Expression<Func<Image, bool>> predicate)
    {
        return await _context.Images
            .AsNoTracking()
            .Where(predicate)
            .ToListAsync();
    }
}
```

---

### 📡 REST API Reference & Status Codes

#### Endpoint Specifications
* **Method:** `POST`
* **Route:** `/api/images/search`
* **Content-Type:** `application/json`

#### Request Body
All fields are optional. Only fields to filter on need to be sent:

```json
{
  "id": 15,
  "fileName": "avatar.png",
  "url": "https://cdn.example.com",
  "createdBy": "admin"
}
```

#### HTTP Response Status Codes

| Status Code | Status | Condition / Scenario | Response Payload |
|---|---|---|---|
| **`200 OK`** | OK | Matching records found. | Standardized `ApiResponseDto` with list of items. |
| **`204 No Content`** | No Content | General query executed without `Id`, but 0 matches were found. | Empty response body. |
| **`404 Not Found`** | Not Found | A specific `Id` was queried (`filter.Id.HasValue`) but did not exist. | `{"isSuccess": false, "message": "Image not found"}` |
| **`400 Bad Request`** | Bad Request | Model state failed validation (`!ModelState.IsValid`). | `{"isSuccess": false, "message": "Invalid filter data"}` |
| **`500 Internal Server Error`** | Server Error | Unhandled server exception occurred. | `{"isSuccess": false, "message": "Unexpected error: ..."}` |

#### Sample Response (`200 OK`)

```json
{
  "isSuccess": true,
  "data": [
    {
      "id": 15,
      "fileName": "avatar.png",
      "url": "https://cdn.example.com/images/avatar.png",
      "createdBy": "admin"
    }
  ],
  "message": null
}
```

#### Sample cURL Request

```bash
curl -X POST "https://localhost:7001/api/images/search" \
     -H "Content-Type: application/json" \
     -d '{
           "fileName": "profile",
           "createdBy": "kerem"
         }'
```

---

### 📊 Comparison Matrix

| Capability | `PredicateBuilder` (This Project) | Conventional `IQueryable.Where()` | Dynamic LINQ (String-Based) | Raw SQL / Dapper String Concatenation |
|---|---|---|---|---|
| **Type Safety (Compile-time)** | ✔️ 100% Type-Safe | ✔️ 100% Type-Safe | ❌ Runtime validation only | ❌ No type safety |
| **Dynamic `OR` Conditions** | ✔️ Trivial (`predicate.Or(...)`) | ❌ Difficult / Impossible | ✔️ Supported | ✔️ Supported |
| **Decoupled Repositories** | ✔️ Passes as clean `Expression` | ⚠️ Requires leaking `IQueryable` | ❌ String coupling | ❌ Raw SQL coupling |
| **SQL Injection Immunity** | ✔️ Immune (EF Core parameterization) | ✔️ Immune | ⚠️ Requires strict sanitization | ❌ High risk |
| **Refactoring Support** | ✔️ Full IDE rename/refactor support | ✔️ Supported | ❌ Hidden in magic strings | ❌ Hidden in magic strings |

---

### ⚡ Performance & Best Practices

> [!TIP]
> **Use AsNoTracking:** For read-only search operations, always attach `.AsNoTracking()` to your EF Core query. This bypasses the EF Core Change Tracker, drastically minimizing memory allocation and execution latency.

> [!NOTE]
> **Collation & LIKE Queries:** `string.Contains` translates to `LIKE '%value%'` in relational providers. In PostgreSQL, consider using `EF.Functions.ILike` for case-insensitive matching if CI collation is not enabled.

> [!IMPORTANT]
> **Caution with Closures:** When building predicates inside loops (e.g. `foreach`), copy the iteration variable into a local variable (`string tag = item;`). Failure to do so may cause C# closure capture to bind all predicates to the loop's final element.

---

### 🛠 Tech Stack & Dependencies

* **Platform:** .NET 6.0 / 7.0 / 8.0+
* **Language:** C# 10.0+
* **Key Libraries:**
  * `Microsoft.AspNetCore.Mvc`
  * `AutoMapper`
  * `System.Linq.Expressions`
  * `Microsoft.EntityFrameworkCore` (Recommended for data access)

---

### 📄 License

This project is licensed under the [MIT License](LICENSE).
