namespace Domain.Enums
{
    public enum UserRole
    {
        Owner = 1,      // Şirket sahibi - her şeye yetkili
        Manager = 2,    // Yönetici / puantör - sahibi gibi kayıt yönetir, kullanıcı yönetemez
        Driver = 3      // Operatör / şoför - sadece kendi kayıtlarını girer
    }

    public enum EmploymentType
    {
        Employee = 1,       // Kendi personeli
        Subcontractor = 2   // Dışarıdan saatlik/günlük kiralanan operatör
    }

    public enum PayType
    {
        Undefined = 0,  // Ücret tanımlanmamış
        Hourly = 1,     // Saatlik
        Daily = 2,      // Günlük (yevmiye)
        Monthly = 3     // Aylık maaş
    }

    public enum MachineType
    {
        Excavator = 1,      // Ekskavatör (paletli/lastikli)
        BackhoeLoader = 2,  // Kazıcı yükleyici (JCB / beko loder)
        WheelLoader = 3,    // Lastikli yükleyici (loder)
        Dozer = 4,          // Dozer
        Grader = 5,         // Greyder
        Roller = 6,         // Silindir
        DumpTruck = 7,      // Damperli kamyon
        MiniExcavator = 8,  // Mini ekskavatör
        Breaker = 9,        // Kırıcı
        Other = 99
    }

    public enum MachineOwnership
    {
        Owned = 1,
        Rented = 2  // Dışarıdan kiralanmış makine
    }

    public enum MeterType
    {
        HourMeter = 1,  // Saatmetre (iş makineleri)
        Odometer = 2    // Kilometre (kamyonlar)
    }

    /// <summary>Müşteriye hangi birimden fatura edilir? Kamyonlar saatle değil sefer, m³ veya kg ile hesaplanır.</summary>
    public enum BillingUnit
    {
        Hour = 1,
        Trip = 2,
        CubicMeter = 3,
        Kilogram = 4
    }

    public enum SiteStatus
    {
        Active = 1,
        OnHold = 2,
        Completed = 3
    }

    public enum RecordStatus
    {
        Pending = 1,    // Onay bekliyor
        Approved = 2    // Sahibi/yönetici onayladı
    }

    public enum RecordType
    {
        WorkLog = 1,
        FuelEntry = 2,
        Expense = 3
    }

    public enum FuelType
    {
        Diesel = 1,     // Motorin
        Gasoline = 2,   // Benzin
        AdBlue = 3
    }

    public enum PaymentMethod
    {
        CompanyCard = 1,    // Şirket kartı / taşıt tanıma
        StationAccount = 2, // İstasyon cari hesap
        Cash = 3,           // Şirket nakit
        PaidByDriver = 4,   // Operatör kendi cebinden ödedi (iade edilecek)
        BankTransfer = 5
    }

    public enum ExpenseCategory
    {
        Repair = 1,         // Arıza / tamir
        Parts = 2,          // Yedek parça
        Tire = 3,           // Lastik
        DumpFee = 4,        // Döküm sahası ücreti
        Toll = 5,           // Köprü / otoyol
        Transport = 6,      // Lowbed / makine nakliye
        Food = 7,           // Yemek
        Rental = 8,         // Makine kirası
        Permit = 9,         // Ruhsat / izin / harç
        Insurance = 10,     // Sigorta / muayene
        Other = 99
    }

    public enum DriverPaymentType
    {
        Advance = 1,        // Avans
        Salary = 2,         // Maaş / hakediş ödemesi
        Bonus = 3,          // Prim
        Deduction = 4,      // Kesinti (ceza, hasar vb.) - borcu azaltır
        Reimbursement = 5   // Operatörün cebinden yaptığı masrafın iadesi
    }

    public enum CustomerPaymentType
    {
        Payment = 1,        // Yapılan işin ödemesi
        Advance = 2         // Peşinat: iş başlamadan / sürerken önden alınan para, hakedişten düşülür
    }

    public enum MaintenanceType
    {
        OilChange = 1,      // Yağ değişimi
        FilterChange = 2,   // Filtre
        PeriodicService = 3,// Periyodik bakım
        Repair = 4,         // Arıza
        Greasing = 5,       // Gresleme
        Tire = 6,           // Lastik / palet
        Other = 99
    }

    public enum AlertMetric
    {
        WorkLogHours = 1,           // Günlük çalışma saati
        WorkLogMeterDifference = 2, // Girilen saat ile saatmetre farkı arasındaki sapma
        WorkLogTripCount = 3,       // Sefer sayısı
        FuelLiters = 10,            // Tek seferde alınan litre
        FuelAmount = 11,            // Tek seferde yakıt tutarı (TL)
        FuelUnitPrice = 12,         // Litre birim fiyatı
        ExpenseAmount = 20          // Masraf tutarı
    }

    public enum ComparisonOperator
    {
        GreaterThan = 1,
        LessThan = 2
    }

    public enum AlertSeverity
    {
        Info = 1,
        Warning = 2,
        Critical = 3
    }

    public enum AlertStatus
    {
        Open = 1,
        Resolved = 2,
        Dismissed = 3
    }

    public enum AlertSource
    {
        Rule = 1,           // Sahibinin tanımladığı kural
        ServiceDue = 2,     // Bakım zamanı geldi
        MeterRollback = 3,  // Saatmetre geri gitti
        MissingRate = 4,    // Ücreti tanımsız operatör
        DocumentExpiry = 5  // Muayene / sigorta / operatör belgesi süresi doluyor
    }
}
