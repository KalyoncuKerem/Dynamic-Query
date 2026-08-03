# 🔍 Dynamic Query & PredicateBuilder (.NET / C#)

[**Türkçe**](#türkçe) | [**English**](#english)

---

<a name="türkçe"></a>
## 🇹🇷 Türkçe

### 📋 Proje Hakkında
**Dynamic Query**, C# ve .NET ekosisteminde **LINQ Expression Tree** yapılarını kullanarak veritabanı veya koleksiyon sorgularını dinamik, modüler ve performanslı bir şekilde filtrelemeyi sağlayan örnek bir mimari yaklaşımdır.

Bu projede, `PredicateBuilder` sınıfı sayesinde `And`, `Or`, `Not` operatörleri ile çalışma zamanında (runtime) dinamik `Expression<Func<T, bool>>` şart cümleleri oluşturulur ve Entity Framework Core / LINQ sorgularına uygulanır.

### ✨ Öne Çıkan Özellikler
- **Dinamik LINQ Filtreleme**: `null` veya boş olan arama kriterlerini otomatik olarak pas geçer, yalnızca gönderilen filtreleri sorguya `AND` / `OR` ile dahil eder.
- **Parametre Yeniden Eşleme (ParameterRebinder)**: Farklı lambda expression parametrelerini (`x => ...`, `y => ...`) çakışma olmadan güvenle birleştirir (`ExpressionVisitor`).
- **Katmanlı Mimari Örneği**:
  - **Core Layer**: `PredicateBuilder` generic sınıfı.
  - **Business Layer**: `ImageManager` ile servis seviyesinde dinamik filtre kullanımı.
  - **WebAPI Layer**: `ImagesController` üzerinden `POST /api/images/search` endpoint'i.
- **Tip Güvenli (Type-Safe)**: String bazlı SQL injection riskleri barındırmaz, %100 C# Expression ağaçları ile çalışır.

### 🏗️ Proje Yapısı

```
Dynamic-Query/
│
├── 📁 Core / DynamicQuery
│   └── 📄 PredicateBuilder.cs    # Dinamik LINQ Expression birleştirici & ParameterRebinder
│
├── 📁 Business / Managers
│   └── 📄 ImageManager.cs         # Dinamik predicate oluşturan iş mantığı (Service)
│
└── 📁 WebAPI / Controllers
    └── 📄 ImagesController.cs      # Dinamik filtre endpoint'i (API Controller)
```

### 🚀 Kullanım Örneği

#### 1. `PredicateBuilder` ile Dinamik Predicate Oluşturma
```csharp
using MyProject.Core.DynamicQuery;

// Başlangıç için her zaman 'true' dönen bir predicate başlatılır
var predicate = PredicateBuilder.True<Image>();

// Koşullu olarak şartlar eklenir
if (filter.Id.HasValue)
    predicate = predicate.And(x => x.Id == filter.Id.Value);

if (!string.IsNullOrEmpty(filter.FileName))
    predicate = predicate.And(x => x.FileName.Contains(filter.FileName));

if (!string.IsNullOrEmpty(filter.CreatedBy))
    predicate = predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy));

// Elde edilen predicate ORM / LINQ sorgusuna verilir
var results = await _imageDao.GetTextAsync(predicate);
```

#### 2. API Üzerinden Filtreleme (HTTP POST Request)
`POST /api/images/search`

**Request Body:**
```json
{
  "fileName": "landscape",
  "createdBy": "admin"
}
```

---

<a name="english"></a>
## 🇬🇧 English

### 📋 About The Project
**Dynamic Query** demonstrates an architectural pattern in C# and .NET for constructing dynamic, modular, and high-performance database or collection queries using **LINQ Expression Trees**.

By leveraging the `PredicateBuilder` class, you can build runtime `Expression<Func<T, bool>>` expressions combined with `And`, `Or`, and `Not` logical operators, seamlessly integrating them with Entity Framework Core or LINQ providers.

### ✨ Key Features
- **Dynamic LINQ Filtering**: Automatically ignores `null` or empty search parameters and appends active filters using `AND` / `OR` logic.
- **Parameter Rebinding (ParameterRebinder)**: Safely merges different lambda expression parameters (`x => ...`, `y => ...`) without parameter mismatch errors using `ExpressionVisitor`.
- **Layered Architecture Demonstration**:
  - **Core Layer**: Generic `PredicateBuilder` utility.
  - **Business Layer**: `ImageManager` demonstrating dynamic query composition.
  - **WebAPI Layer**: `ImagesController` offering a `POST /api/images/search` REST endpoint.
- **Type-Safe**: Zero risk of string-based SQL injection; operates entirely on C# strongly-typed Expression Trees.

### 🏗️ Project Structure

```
Dynamic-Query/
│
├── 📁 Core / DynamicQuery
│   └── 📄 PredicateBuilder.cs    # Dynamic LINQ Expression composer & ParameterRebinder
│
├── 📁 Business / Managers
│   └── 📄 ImageManager.cs         # Business logic layer composing dynamic predicates
│
└── 📁 WebAPI / Controllers
    └── 📄 ImagesController.cs      # REST API Controller exposing dynamic search endpoint
```

### 🚀 Usage Example

#### 1. Building Dynamic Predicates with `PredicateBuilder`
```csharp
using MyProject.Core.DynamicQuery;

// Initialize a predicate that defaults to 'true'
var predicate = PredicateBuilder.True<Image>();

// Conditionally append criteria
if (filter.Id.HasValue)
    predicate = predicate.And(x => x.Id == filter.Id.Value);

if (!string.IsNullOrEmpty(filter.FileName))
    predicate = predicate.And(x => x.FileName.Contains(filter.FileName));

if (!string.IsNullOrEmpty(filter.CreatedBy))
    predicate = predicate.And(x => x.CreatedBy.Contains(filter.CreatedBy));

// Pass the compiled predicate to your ORM / LINQ query
var results = await _imageDao.GetTextAsync(predicate);
```

#### 2. Filtering via REST API (HTTP POST Request)
`POST /api/images/search`

**Request Body:**
```json
{
  "fileName": "landscape",
  "createdBy": "admin"
}
```

---

### 🛠️ Requirements & Setup
- **.NET SDK**: 6.0 / 7.0 / 8.0+
- **Packages Used**: `Microsoft.AspNetCore.Mvc`, `AutoMapper`

---

### 📄 License
This project is open-source and available under the [MIT License](LICENSE).
