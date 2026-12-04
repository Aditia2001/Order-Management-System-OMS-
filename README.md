# Order Management System (OMS)

Order Management System merupakan aplikasi sederhana
untuk mengelola pesanan pelanggan, stok produk,
dan perubahan status pesanan.

## Teknologi

- ASP.NET Core Web API (.NET 8)
- React, Vite, dan Tailwind CSS
- SQL Server
- Entity Framework Core
- JWT Authentication
- Serilog
- xUnit

## Arsitektur

Backend menggunakan layered architecture dengan
Repository Pattern, Service Layer, dan Dependency Injection.

Controller -> Service -> Repository -> Database

## Fitur

- Login dan autentikasi JWT
- Daftar produk dan stok
- Pembuatan order dengan beberapa produk
- Detail order
- Filter dan pagination order
- Perubahan status order
- Pembatalan order dan pengembalian stok
- Idempotency
- Concurrency handling
- Error handling dan logging

## Cara Instalasi

### Prasyarat

- .NET 8 SDK
- Node.js
- SQL Server
- Git

### 1. Clone Repository

```bash
git clone <repository-url>
cd order-management-system
```

### 2. Setup Backend

Masuk ke direktori backend.

```bash
cd Backend/OMS.API
dotnet restore
```

Sesuaikan connection string pada file `appsettings.json`
dengan konfigurasi SQL Server yang digunakan.

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=OMS_DB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Konfigurasi JWT Key dan password admin menggunakan
User Secrets.

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-key"
dotnet user-secrets set "Seed:AdminPassword" "YourAdminPassword"
```

Gunakan JWT Key acak dan aman, minimal 32 byte.

Install Entity Framework Core CLI jika belum tersedia.

```bash
dotnet tool install --global dotnet-ef --version "8.*"
```

Jalankan migration dan seeder untuk membuat database
serta mengisi data awal.

```bash
dotnet ef database update
dotnet run -- --seed
```

Jalankan backend.

```bash
dotnet run
```

Backend dapat diakses melalui:

http://localhost:5237

### 3. Setup Frontend

Buka terminal baru dari root project.

```bash
cd Frontend/oms-web
npm install
```

Buat file `.env` dengan konfigurasi berikut.

```env
VITE_API_BASE_URL=http://localhost:5237/api
```

Jalankan frontend.

```bash
npm run dev
```

Frontend dapat diakses melalui:

http://localhost:5173

### 4. Login

- Username: admin
- Password: sesuai password yang dikonfigurasi
  pada User Secrets.

## API Endpoints

| Method | Endpoint                | Keterangan                             |
| ------ | ----------------------- | -------------------------------------- |
| POST   | /api/auth/login         | Login                                  |
| GET    | /api/auth/me            | Informasi user                         |
| GET    | /api/customers          | Daftar customer                        |
| GET    | /api/products           | Daftar produk                          |
| GET    | /api/products/{id}      | Detail produk                          |
| POST   | /api/orders             | Membuat order                          |
| GET    | /api/orders             | Daftar order                           |
| GET    | /api/orders/{id}        | Detail order                           |
| PATCH  | /api/orders/{id}/status | Mengubah status atau membatalkan order |

## Alur Status Order

- Pending -> Confirmed atau Cancelled
- Confirmed -> Shipped atau Cancelled
- Shipped -> Delivered
- Delivered dan Cancelled tidak dapat diubah kembali.

Stok produk dikurangi ketika order dibuat dan
dikembalikan ketika order dibatalkan.

## Concurrency Handling

### Skenario A - Concurrent Stock Deduction

Menggunakan Atomic SQL Update melalui ExecuteUpdateAsync
pada Entity Framework Core.

Pengurangan stok hanya dilakukan apabila stok tersedia
lebih besar atau sama dengan jumlah yang diminta.

SQL Server menangani locking ketika proses update
berlangsung.

Jika stok tidak mencukupi, request ditolak dengan
HTTP 422.

Database juga menggunakan check constraint untuk
mencegah stok bernilai negatif.

### Skenario B - Concurrent Status Update

Menggunakan Optimistic Locking dengan RowVersion
pada SQL Server.

Setiap perubahan status menggunakan RowVersion
dari data order yang sebelumnya diambil.

Apabila order sudah diubah oleh request lain,
request dengan RowVersion lama akan ditolak
dengan HTTP 409 Conflict.

Dengan demikian, perubahan status antar-admin
tidak saling menimpa.

### Skenario C - Concurrent Idempotent Create

Menggunakan Idempotency-Key yang dikirim melalui
HTTP header ketika membuat order.

IdempotencyKey memiliki unique index pada database
untuk mencegah pembuatan order secara duplikat.

Request Hash digunakan untuk membandingkan isi request.

- Key dan payload sama: mengembalikan order yang sudah ada.
- Key sama tetapi payload berbeda: HTTP 409 Conflict.

Pendekatan ini dipilih karena pengecekan pada frontend
saja tidak cukup untuk mencegah double order,
terutama ketika request masuk secara bersamaan.

## Race Condition Tambahan

### 1. Double Cancellation

Dua request dapat mencoba membatalkan order yang sama
secara bersamaan sehingga stok berpotensi dikembalikan
dua kali.

Pencegahan menggunakan RowVersion dan Database Transaction
agar hanya satu pembatalan yang berhasil.

### 2. Concurrent Create dan Cancel Order

Pembuatan dan pembatalan order dapat terjadi secara
bersamaan pada produk yang sama.

Pengurangan dan pengembalian stok menggunakan
Atomic SQL Update untuk mencegah lost update
dan menjaga konsistensi stok.

## Database Transaction

Database Transaction digunakan pada proses pembuatan
dan pembatalan order.

Apabila salah satu proses gagal, seluruh perubahan
dalam transaksi akan di-rollback.

Hal ini dilakukan untuk menjaga konsistensi antara
data order, order item, dan stok produk.

## Error Handling

Menggunakan Global Exception Middleware untuk
menghasilkan format error response yang konsisten.

HTTP Status Code yang digunakan:

- 400: Request tidak valid
- 401: Unauthorized
- 404: Data tidak ditemukan
- 409: Konflik data
- 422: Validasi bisnis gagal
- 500: Internal Server Error

## Logging

Menggunakan Serilog untuk structured logging.

Setiap request memiliki Correlation ID untuk
mempermudah tracing request dan error.

File log disimpan pada direktori Logs di backend.

## Pemilihan Database

SQL Server dipilih karena mendukung Database Transaction,
Atomic SQL Update, Database Constraint, dan RowVersion
untuk kebutuhan concurrency handling.

Pengelolaan struktur database menggunakan
Entity Framework Core Migration.

## Testing

Pengujian API dilakukan secara manual menggunakan Postman.

Automated Integration Test menggunakan xUnit untuk
menguji Concurrent Stock Deduction.

Skenario pengujian:

- Stok awal produk: 15
- Order pertama: 10 unit
- Order kedua: 10 unit
- Kedua request dijalankan secara concurrent

Hasil pengujian:

- Satu order berhasil.
- Satu order ditolak.
- Hanya satu order tersimpan pada database.
- Stok akhir produk: 5.

Pengujian menggunakan database terpisah dengan nama
OMS_TEST_DB agar tidak mengganggu database utama.

Jalankan pengujian dari root project.

```bash
dotnet test
```

## Author

Aditia Rafli Ilyasa
