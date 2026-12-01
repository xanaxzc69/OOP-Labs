using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ClinicApp.Comparators;
using ClinicApp.Enums;
using ClinicApp.Events;
using ClinicApp.Extensions;
using ClinicApp.Interfaces;
using ClinicApp.Managers;
using ClinicApp.Models;
using ClinicApp.Utils;

namespace ClinicApp;

class Program
{
    // Уся робота програми — через єдиний об'єкт clinic
    static Clinic clinic = new Clinic("Медична клініка «Здоров'я»");
    static bool inputClosed = false;

    static void Main()
    {
        // Фіксуємо InvariantCulture, інакше дробові числа на різних
        // комп'ютерах виводитимуться то з крапкою, то з комою
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

        Console.OutputEncoding = Encoding.UTF8;
        // У консолі Windows кирилиця коректно читається лише в Unicode
        if (OperatingSystem.IsWindows() && !Console.IsInputRedirected)
            Console.InputEncoding = Encoding.Unicode;
        else
            Console.InputEncoding = Encoding.UTF8;

        Console.WriteLine($"=== {clinic.Name} ===");

        // Задача 1 (Lab13): підписуємося ДО створення початкових даних,
        // інакше записи з SeedAppointments пройдуть повз обробник
        clinic.Appointments.AppointmentBooked += OnAppointmentBookedConsole;

        SeedPatients();
        SeedDoctors();
        SeedAppointments();
        SeedMedicalRecords();
        DemoEnums();
        DemoWorkSchedule();
        DemoFormatter();
        DemoOverloads();
        DemoValidation();
        DemoPolymorphism();
        DemoInterfaces();
        DemoNewVersusOverride();
        DemoVipDiscount();
        DemoRepository();
        SeedTreatmentPlans();
        // Задача 4 (Lab12): питаємо про сесію вже після початкових даних,
        // щоб перевірка на дублікати мала з чим порівнювати
        TryLoadSession();
        MainMenu();

        Console.WriteLine("До побачення!");
    }

    // ===== Задача 1 (Lab13). Перший підписник =====
    //
    // Звичайний метод із сигнатурою, яку вимагає EventHandler<T>:
    // (object sender, T e). Меню його ніде не викликає — рядок
    // з'являється сам, щойно менеджер підніме подію.
    static void OnAppointmentBookedConsole(object sender, AppointmentEventArgs e)
    {
        Console.WriteLine($"[EVENT] Запис #{e.AppointmentId} створено: " +
                          $"пацієнт #{e.PatientId} → лікар #{e.DoctorId}, " +
                          $"{e.ScheduledAt.ToString("dd.MM.yyyy HH:mm")}");
    }

    // ===== Початкові дані =====
    static void SeedPatients()
    {
        // 5 пацієнтів, створених різними конструкторами
        Patient p1 = new Patient();                                      // без параметрів
        Patient p2 = new Patient("Іван", "Петренко");                    // (firstName, lastName)
        Patient p3 = new Patient("Олена", "Коваль", new DateTime(1985, 3, 14), BloodType.APositive, "0671234567");
        Patient p4 = new Patient("Марія", "Шевченко", new DateTime(2015, 11, 2), BloodType.OPositive, "0509876543");
        Patient p5 = new Patient("Петро", "Бондар", new DateTime(1955, 7, 20), BloodType.BNegative, "0931112233");
        p3.Email = "olena.koval@gmail.com";

        clinic.Patients.Add(p1);
        clinic.Patients.Add(p2);
        clinic.Patients.Add(p3);
        clinic.Patients.Add(p4);
        clinic.Patients.Add(p5);
        clinic.Patients.DisplayAll();
        Console.WriteLine();
    }

    static void SeedDoctors()
    {
        Doctor d1 = new Doctor("Сергій", "Литвин", Speciality.Therapist, "LIC-1001", "0671112233");
        Doctor d2 = new Doctor("Ірина", "Ткач", Speciality.Cardiologist, "LIC-1002", "0502223344");
        Doctor d3 = new Doctor("Андрій", "Гнатюк", Speciality.Surgeon);
        Doctor d4 = new Doctor();

        // Задача 2: графік — одне значення типу WorkSchedule
        d2.Schedule = new WorkSchedule(10, 18);
        d3.Schedule = new WorkSchedule(14, 22);

        clinic.Doctors.Add(d1);
        clinic.Doctors.Add(d2);
        clinic.Doctors.Add(d3);
        clinic.Doctors.Add(d4);
        clinic.Doctors.DisplayAll();
        Console.WriteLine();
    }

    static void SeedAppointments()
    {
        DateTime tomorrow = DateTime.Today.AddDays(1);

        // Задача 3: кожен вид прийому створюється своїм методом менеджера
        clinic.Appointments.Book(1, 1, tomorrow.AddHours(9));                 // звичайний
        clinic.Appointments.Book(3, 2, tomorrow.AddHours(11), 45);            // звичайний
        clinic.Appointments.BookUrgent(5, 3, tomorrow.AddHours(15),
                                       "гострий біль", 20);                   // терміновий
        clinic.Appointments.BookUrgent(2, 1, tomorrow.AddHours(10),
                                       "висока температура");                 // терміновий
        clinic.Appointments.BookSpecialist(4, 2, tomorrow.AddHours(12),
                                           "кардіологія", 40);                // консультація

        // Некоректні ID — менеджер їх відхиляє
        clinic.Appointments.Book(99, 1, tomorrow.AddHours(13));
        clinic.Appointments.Book(1, 99, tomorrow.AddHours(13));

        clinic.Appointments.Cancel(4, "Пацієнт переніс візит");
        Console.WriteLine();
    }

    // ===== Задача 1. Enum замість магічних рядків =====
    static void DemoEnums()
    {
        Console.WriteLine("=== Задача 1. Enum замість рядків ===");
        Appointment[] all = clinic.Appointments.GetAll();
        Console.WriteLine($"Статус першого запису: {all[0].Status}");
        Console.WriteLine($"all[0].Status == AppointmentStatus.Scheduled -> {all[0].Status == AppointmentStatus.Scheduled}");

        Console.Write("Усі стани запису:");
        foreach (AppointmentStatus status in Enum.GetValues(typeof(AppointmentStatus)))
        {
            Console.Write(" " + status);
        }
        Console.WriteLine();

        Console.WriteLine($"Значень у BloodType: {Enum.GetValues(typeof(BloodType)).Length}");
        Console.WriteLine($"Значень у Speciality: {Enum.GetValues(typeof(Speciality)).Length}");
        Console.WriteLine("Одруківку на кшталт \"Sheduled\" тепер не написати — не скомпілюється.");
        Console.WriteLine();
    }


    // ===== Задача 2. struct WorkSchedule =====
    static void DemoWorkSchedule()
    {
        Console.WriteLine("=== Задача 2. struct WorkSchedule (value type) ===");
        Doctor doctor = clinic.Doctors.GetAll()[0];

        WorkSchedule copy = doctor.Schedule;            // структура копіюється при присвоєнні
        doctor.Schedule = new WorkSchedule(7, 15);      // міняємо графік лікаря

        Console.WriteLine($"Графік лікаря тепер: {doctor.Schedule.Display}");
        Console.WriteLine($"Зроблена раніше копія не змінилась: {copy.Display}");
        Console.WriteLine($"Годин на день: {doctor.Schedule.HoursPerDay}, працює зараз: {doctor.Schedule.IsNow}");
        Console.WriteLine($"Contains(8): {doctor.Schedule.Contains(8)}, Contains(20): {doctor.Schedule.Contains(20)}");
        Console.WriteLine($"ToString(): {doctor.Schedule}");

        try
        {
            WorkSchedule nonsense = new WorkSchedule(20, 6);
            Console.WriteLine(nonsense.Display);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Графік 20–6 відхилено: {ex.Message}");
        }
        Console.WriteLine();
    }


    // ===== Задача 3. Статичний клас та індексатори =====
    static void DemoFormatter()
    {
        Console.WriteLine("=== Задача 3. ClinicFormatter та індексатор ===");
        Console.WriteLine($"{BloodType.APositive} -> {ClinicFormatter.FormatBloodType(BloodType.APositive)}");
        Console.WriteLine($"{BloodType.BNegative} -> {ClinicFormatter.FormatBloodType(BloodType.BNegative)}");
        Console.WriteLine($"{Speciality.Cardiologist} -> {ClinicFormatter.FormatSpeciality(Speciality.Cardiologist)}");
        Console.WriteLine($"Вік: {ClinicFormatter.FormatAge(41)}, {ClinicFormatter.FormatAge(33)}, " +
                          $"{ClinicFormatter.FormatAge(16)}, {ClinicFormatter.FormatAge(11)}");
        Console.WriteLine($"Телефон: 0501234567 -> {ClinicFormatter.FormatPhone("0501234567")}");

        // Індексатор: замість FindById(3) — просто [2]
        Console.WriteLine($"clinic.Patients[2]: {clinic.Patients[2]}");
        Console.WriteLine($"clinic.Doctors[1]: {clinic.Doctors[1]}");
        Console.WriteLine($"clinic.Appointments[0]: {clinic.Appointments[0]}");
        Console.WriteLine();
    }


    // ===== Задача 4. Перевантаження, out, ?. та ?? =====
    static void DemoOverloads()
    {
        Console.WriteLine("=== Задача 4. Перевантаження методів і параметр out ===");

        // Один і той самий виклик — різні методи, компілятор обирає за типом аргументу
        Doctor[] byText = clinic.Doctors.FindBySpeciality("кард");
        Doctor[] byEnum = clinic.Doctors.FindBySpeciality(Speciality.Cardiologist);
        Console.WriteLine($"FindBySpeciality(\"кард\"): {byText.Length}; " +
                          $"FindBySpeciality(Speciality.Cardiologist): {byEnum.Length}");

        DateTime tomorrow = DateTime.Today.AddDays(1);
        Appointment[] byDate = clinic.Appointments.GetByDate(tomorrow);
        Appointment[] byNumbers = clinic.Appointments.GetByDate(tomorrow.Year, tomorrow.Month, tomorrow.Day);
        Console.WriteLine($"GetByDate(DateTime): {byDate.Length}; GetByDate(рік, місяць, день): {byNumbers.Length}");

        // Патерн TryXxx: bool + результат через out
        Patient patient;
        if (clinic.Patients.TryFindById(3, out patient))
        {
            Console.WriteLine($"TryFindById(3): знайдено {patient.FullName}");
        }

        Doctor doctor;
        if (!clinic.Doctors.TryFindById(99, out doctor))
        {
            Console.WriteLine("TryFindById(99): лікаря немає, і це не помилка");
        }

        Patient[] aPositive = clinic.Patients.FindByBloodType(BloodType.APositive);
        Console.WriteLine($"Пацієнтів з групою A+: {aPositive.Length}");

        // ?. не звертається до null-об'єкта, ?? підставляє значення за замовчуванням
        Patient missing = clinic.Patients[100];
        Console.WriteLine($"Пацієнт №101: {missing?.FullName ?? "такого пацієнта немає"}");
        Console.WriteLine($"Графік 51-го лікаря: {clinic.Doctors[50]?.Schedule.Display ?? "такого лікаря немає"}");
        Console.WriteLine($"Email третього пацієнта: {clinic.Patients[2]?.Email ?? "не вказано"}");
        Console.WriteLine();
    }


    // ===== Задача 4. Тестові медичні записи =====
    static void SeedMedicalRecords()
    {
        DateTime today = DateTime.Today;

        // Пацієнт 1 — діагноз, аналіз і рецепт
        clinic.MedicalRecords.Add(new Diagnosis(1, 1, today.AddDays(-40),
            "I10", "Гіпертонічна хвороба", true));
        clinic.MedicalRecords.Add(new LabResult(1, 1, today.AddDays(-35),
            "Гемоглобін", 145, "г/л", "120–160", true));
        clinic.MedicalRecords.Add(new Prescription(1, 1, today.AddDays(-20),
            "Лізиноприл", "10 мг", 30, "1 раз на добу вранці"));

        // Пацієнт 3 — аналіз поза нормою і прострочений рецепт
        clinic.MedicalRecords.Add(new Diagnosis(3, 2, today.AddDays(-15),
            "J06", "Гостра респіраторна інфекція", false));
        clinic.MedicalRecords.Add(new LabResult(3, 2, today.AddDays(-14),
            "Глюкоза", 7.8, "ммоль/л", "3.9–5.5", false));
        clinic.MedicalRecords.Add(new Prescription(3, 2, today.AddDays(-60),
            "Амоксицилін", "500 мг", 7, "3 рази на добу після їжі"));

        // Пацієнт 5 — хронічний діагноз і чинний рецепт
        clinic.MedicalRecords.Add(new Diagnosis(5, 3, today.AddDays(-200),
            "E11", "Цукровий діабет 2 типу", true));
        clinic.MedicalRecords.Add(new Prescription(5, 3, today.AddDays(-10),
            "Метформін", "850 мг", 90, "2 рази на добу під час їжі"));

        Console.WriteLine();
    }

    // ===== Задача 4. Демонстрація поліморфізму =====
    static void DemoPolymorphism()
    {
        Console.WriteLine("=== Поліморфізм: один масив — різні типи записів ===");

        MedicalRecord[] records = clinic.MedicalRecords.GetByPatient(1);
        Console.WriteLine($"Усі записи пацієнта #1 (тип масиву — MedicalRecord[], записів {records.Length}):");

        // Цикл однаковий для всіх, але кожен об'єкт відповідає по-своєму
        for (int i = 0; i < records.Length; i++)
        {
            Console.WriteLine($"  {records[i].GetRecordType()} -> {records[i].GetSummary()}");
            Console.WriteLine($"     реальний тип: {records[i].GetType().Name}, активний: {records[i].IsActive()}");
        }

        Console.WriteLine();
        clinic.MedicalRecords.DisplayPatientSummary(1);
        Console.WriteLine();
    }

    // ===== Задачі 3–4. Валідація та перехоплення винятків =====
    static void DemoValidation()
    {
        Console.WriteLine("=== Задачі 3–4. Інкапсуляція та валідація ===");

        TryBlock("Порожнє ім'я", () => { Patient p = new Patient("", "Тест"); });
        TryBlock("Ім'я довше 50 символів", () => { Patient p = new Patient(new string('А', 51), "Тест"); });
        TryBlock("Телефон із 5 цифр", () => { clinic.Patients[0].Phone = "05012"; });
        TryBlock("Телефон із літерами", () => { clinic.Patients[0].Phone = "05012ABCDE"; });
        TryBlock("Дата народження в майбутньому",
                 () => { clinic.Patients[0].DateOfBirth = DateTime.Today.AddYears(1); });
        TryBlock("Дата народження раніше 1900 року",
                 () => { clinic.Patients[0].DateOfBirth = new DateTime(1850, 5, 1); });
        TryBlock("Порожній номер ліцензії", () => { clinic.Doctors[0].LicenseNumber = "   "; });
        TryBlock("Тривалість прийому 0 хвилин",
                 () => { Appointment a = new Appointment(1, 1, DateTime.Today.AddDays(1), 0); });
        TryBlock("Графік 20–6", () => { WorkSchedule w = new WorkSchedule(20, 6); });
        TryBlock("Графік із годиною 25", () => { WorkSchedule w = new WorkSchedule(9, 25); });
        TryBlock("Email без домену", () => { clinic.Patients[0].Email = "andriy@mail"; });
        TryBlock("Коректний email", () => { clinic.Patients[0].Email = "andriy@example.com"; });
        TryBlock("Порожній email (дозволено)", () => { clinic.Patients[0].Email = ""; });

        Console.WriteLine("Жоден із цих випадків не зіпсував дані — програма працює далі.");
        Console.WriteLine();
    }

    // Виконує дію і показує, який виняток вона кинула
    static void TryBlock(string title, Action action)
    {
        try
        {
            action();
            Console.WriteLine($"  {title}: значення прийнято");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine($"  {title} -> ArgumentOutOfRangeException: {ex.Message}");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"  {title} -> ArgumentException: {ex.Message}");
        }
    }

    // ===== Задача 5. VIP-знижка 20% для будь-якого виду прийому =====
    static void DemoVipDiscount()
    {
        Console.WriteLine("=== VIP-знижка 20% ===");

        DateTime tomorrow = DateTime.Today.AddDays(1);

        Appointment regular = new RegularAppointment(1, 1, tomorrow.AddHours(9), 30);
        Appointment urgent = new UrgentAppointment(1, 1, tomorrow.AddHours(9), "гострий біль", 30);
        Appointment specialist = new SpecialistAppointment(1, 1, tomorrow.AddHours(9), "кардіологія", 30);

        Console.WriteLine("Без знижки:");
        Console.WriteLine($"  {regular.GetDescription()}: {regular.GetCost()} грн");
        Console.WriteLine($"  {urgent.GetDescription()}: {urgent.GetCost()} грн");
        Console.WriteLine($"  {specialist.GetDescription()}: {specialist.GetCost()} грн");

        // Один і той самий рядок коду робить VIP-ом будь-який вид прийому:
        // підкласи для цього не знадобились
        regular.DiscountMultiplier = 0.8m;
        urgent.DiscountMultiplier = 0.8m;
        specialist.DiscountMultiplier = 0.8m;

        Console.WriteLine("Зі знижкою 20%:");
        Console.WriteLine($"  {regular.GetDescription()}: {regular.GetCost()} грн");
        Console.WriteLine($"  {urgent.GetDescription()}: {urgent.GetCost()} грн (базова × 1.5 × 0.8)");
        Console.WriteLine($"  {specialist.GetDescription()}: {specialist.GetCost()} грн (базова × 1.3 × 0.8)");

        // Перевірка варіанта з підкласами показала, чому він не підходить:
        // клас VipUrgentAppointment : UrgentAppointment не компілюється в частині
        // GetDescription(), бо той оголошений як sealed override і далі не перевизначається,
        // а успадкуватись від SpecialistAppointment узагалі неможливо — це sealed class.
        Console.WriteLine();
    }

    // ===== Задача 4. Перегляд записів за видом прийому =====
    static void ShowAppointmentsByType()
    {
        Console.WriteLine();
        Console.WriteLine("Який вид прийому показати?");
        Console.WriteLine("1. Термінові");
        Console.WriteLine("2. Консультації спеціаліста");
        Console.WriteLine("3. Звичайні");
        string choice = ReadText("Ваш вибір: ");
        if (inputClosed) return;

        if (choice == "1")
            clinic.Appointments.DisplayList(clinic.Appointments.GetUrgent());
        else if (choice == "2")
            clinic.Appointments.DisplayList(clinic.Appointments.GetSpecialist());
        else if (choice == "3")
            clinic.Appointments.DisplayList(clinic.Appointments.GetRegular());
        else
            Console.WriteLine("Невідомий варіант.");
    }

    // ===== Задача 3. new проти override =====
    static void DemoNewVersusOverride()
    {
        Console.WriteLine("=== Поліморфізм: new проти override ===");

        DateTime tomorrow = DateTime.Today.AddDays(1);
        UrgentAppointment urgent = new UrgentAppointment(1, 1, tomorrow.AddHours(8), "кровотеча", 30);

        // Та сама змінна базового типу вказує на об'єкт підкласу
        Appointment asBase = urgent;

        Console.WriteLine($"Тип змінної: Appointment, реальний тип об'єкта: {urgent.GetType().Name}");
        Console.WriteLine($"asBase.GetDescription() -> {asBase.GetDescription()}");
        Console.WriteLine($"asBase.GetPriority()    -> {asBase.GetPriority()}");
        Console.WriteLine($"urgent.GetPriority()    -> {urgent.GetPriority()}");
        Console.WriteLine($"asBase.GetCost()        -> {asBase.GetCost()} грн " +
                          $"(базова ціна {Appointment.PricePerMinute * 30} грн + 50%)");

        // Відповіді на запитання задачі:
        //
        // 1. Чому GetDescription() через змінну типу Appointment дає опис термінового прийому?
        //    Бо метод оголошений virtual, а в підкласі — override. Для віртуальних методів
        //    .NET використовує пізнє зв'язування: потрібна реалізація обирається під час
        //    виконання за РЕАЛЬНИМ типом об'єкта, а не за типом змінної.
        //
        // 2. Чому GetPriority() через ту саму змінну повертає 3, хоча об'єкт — UrgentAppointment?
        //    Бо в Appointment цей метод не віртуальний, а в UrgentAppointment оголошений
        //    через new. new не перевизначає метод, а лише приховує його: компілятор обирає
        //    реалізацію на етапі компіляції за ТИПОМ ЗМІННОЇ. Змінна має тип Appointment,
        //    тому викликається метод батька, який повертає 3.
        //
        // 3. Що треба змінити, щоб GetPriority() теж працював поліморфно?
        //    В Appointment оголосити метод як public virtual int GetPriority(),
        //    а в UrgentAppointment замінити new на override. Тоді вибір реалізації
        //    теж відбуватиметься за реальним типом об'єкта, і через змінну базового
        //    типу повертатиметься 1.

        Console.WriteLine();
    }

    // ===== Задачі 1-3. Демонстрація інтерфейсів =====
    static void DemoInterfaces()
    {
        Console.WriteLine("=== Інтерфейси: один об'єкт — кілька контрактів ===");

        Appointment[] appointments = clinic.Appointments.GetAll();
        if (appointments.Length == 0) return;

        // Той самий об'єкт під двома «обличчями»
        IPayable payable = appointments[0];
        ICancellable cancellable = appointments[0];
        Console.WriteLine($"Запис #{appointments[0].Id}: сума {payable.Amount} грн " +
                          $"({appointments[0].DurationMinutes} хв × {Appointment.PricePerMinute} грн)");
        Console.WriteLine($"  як IPayable: оплачено? {payable.IsPaid}");
        Console.WriteLine($"  як ICancellable: скасовано? {cancellable.IsCancelled}");
        Console.WriteLine($"  MarkPaid() -> {payable.MarkPaid()}, повторно -> {payable.MarkPaid()}");

        // Скасований запис оплатити не можна
        Appointment cancelled = null;
        for (int i = 0; i < appointments.Length; i++)
        {
            if (appointments[i].IsCancelled) cancelled = appointments[i];
        }
        if (cancelled != null)
        {
            Console.WriteLine($"Скасований запис #{cancelled.Id} (причина: {cancelled.CancellationReason}) " +
                              $"-> MarkPaid() = {cancelled.MarkPaid()}");
        }

        // Розрахунок бачить лише контракт IPayable
        Console.WriteLine($"Заборгованість клініки: {clinic.Billing.GetTotalDebt()} грн");

        // Лікар під контрактом ISchedulable
        Doctor doctor = clinic.Doctors[0];
        if (doctor != null)
        {
            ISchedulable schedulable = doctor;
            DateTime[] slots = schedulable.GetAvailableSlots(DateTime.Today.AddDays(1), 3);
            Console.Write($"Слоти лікаря {doctor.FullName} на завтра:");
            for (int i = 0; i < slots.Length; i++)
            {
                Console.Write(" " + slots[i].ToString("HH:mm"));
            }
            Console.WriteLine();
        }
        Console.WriteLine();
    }

    // ===== Головне меню =====
    static void MainMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("===== ГОЛОВНЕ МЕНЮ =====");
            Console.WriteLine("1. Пацієнти — картотека пацієнтів");
            Console.WriteLine("2. Лікарі — лікарі, графіки та вільні години");
            Console.WriteLine("3. Записи — прийоми до лікарів");
            Console.WriteLine("4. Медична картка — діагнози, аналізи, рецепти");
            Console.WriteLine("5. Рахунки — оплата та заборгованість");
            Console.WriteLine("6. Черга — очікування, прийом");
            Console.WriteLine("7. Звіт клініки — зведена статистика");
            Console.WriteLine("8. Аналітика — рейтинги лікарів і пацієнтів");
            Console.WriteLine("9. Плани лікування — рефлексія, атрибути");
            Console.WriteLine("10. Файли — журнал, звіти, імпорт, сесія");
            Console.WriteLine("11. Звіти — запити LINQ по клініці");
            Console.WriteLine("12. Фільтри — Func, Action, Pipeline");
            Console.WriteLine("13. Розклад на дату — прийоми на обраний день");
            Console.WriteLine("0. Вихід");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed) return;
            if (choice == "0")
            {
                // Задача 4 (Lab13): підсумок подій показуємо і зберігаємо
                // перед збереженням сесії
                clinic.Tracker.PrintSummary();
                clinic.Tracker.SaveSummary();

                // Задача 4 (Lab12): вихід — єдиний момент, коли має сенс
                // запропонувати зберегти те, що користувач наробив за сеанс
                TrySaveSession();
                return;
            }

            if (choice == "1") PatientsMenu();
            else if (choice == "2") DoctorsMenu();
            else if (choice == "3") AppointmentsMenu();
            else if (choice == "4") MedicalRecordsMenu();
            else if (choice == "5") BillingMenu();
            else if (choice == "6") WaitingRoomMenu(clinic);
            else if (choice == "7") clinic.GenerateReport();
            else if (choice == "8") AnalyticsMenu(clinic);
            else if (choice == "9") TreatmentPlansMenu(clinic);
            else if (choice == "10") FilesMenu();
            else if (choice == "11") ReportsMenu(clinic);
            else if (choice == "12") FunctionalMenu(clinic);
            else if (choice == "13") ScheduleMenu();
            else Console.WriteLine("Невідомий пункт меню.");
        }
    }

    // ===== Задача 6 (Lab15). Підменю «Фільтри» =====
    //
    // Меню демонструє кожен інструмент лаби на справжніх даних:
    // методи розширення, збірку умов, набір дій і фасад.
    static void FunctionalMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Фільтри ---");
            Console.WriteLine("1. Неоплачені прийоми і загальна сума");
            Console.WriteLine("2. Майбутні записи дорожчі за N грн");
            Console.WriteLine("3. Повнолітні пацієнти");
            Console.WriteLine("4. Лікарі з хоч одним записом");
            Console.WriteLine("5. Термінові І майбутні");
            Console.WriteLine("6. Термінові АБО прострочені");
            Console.WriteLine("7. Дві дії над кожним записом");
            Console.WriteLine("8. Повний пайплайн: фільтр -> дія");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Оберіть: ");
            if (inputClosed || choice == "0") return;

            Appointment[] all = clinic.Appointments.GetAll();

            if (choice == "1")
            {
                // Ланцюг із методів розширення читається як речення
                Appointment[] unpaid = all.Unpaid().ToArray();
                PrintAppointments(unpaid, "Неоплачених прийомів немає.");
                Console.WriteLine($"Загальна сума: {unpaid.TotalCost().ToString("F2")} грн");
            }
            else if (choice == "2")
            {
                int? threshold = ReadInt("Поріг, грн: ");
                if (threshold == null) continue;   // некоректний ввід не валить програму

                Appointment[] expensive = all.Upcoming().CostAbove(threshold.Value).ToArray();
                PrintAppointments(expensive, $"Майбутніх записів дорожчих за {threshold.Value} грн немає.");
            }
            else if (choice == "3")
            {
                Patient[] adults = clinic.Patients.GetAll().Adults().ToArray();
                if (adults.Length == 0)
                {
                    Console.WriteLine("Повнолітніх пацієнтів немає.");
                    continue;
                }
                for (int i = 0; i < adults.Length; i++)
                {
                    Console.WriteLine($"  {i + 1}. {adults[i]}");
                }
            }
            else if (choice == "4")
            {
                // Колекція прийомів передається параметром — метод
                // розширення не знає, звідки вона взялася
                Doctor[] busy = clinic.Doctors.GetAll().WithAppointments(all).ToArray();
                if (busy.Length == 0)
                {
                    Console.WriteLine("Жоден лікар ще не має записів.");
                    continue;
                }
                for (int i = 0; i < busy.Length; i++)
                {
                    Console.WriteLine($"  {i + 1}. {busy[i].FullName}");
                }
            }
            else if (choice == "5")
            {
                // Дві умови, складені через «і»
                AppointmentFilter filter = new AppointmentFilter()
                    .Add(a => a is UrgentAppointment)
                    .And(a => a.IsUpcoming);

                PrintAppointments(filter.Apply(all).ToArray(),
                                  "Термінових майбутніх записів немає.");
            }
            else if (choice == "6")
            {
                // Ті самі частини, але складені через «або» — записів
                // має бути більше, ніж у попередньому пункті
                AppointmentFilter filter = new AppointmentFilter()
                    .Add(a => a is UrgentAppointment)
                    .Or(a => a.ScheduledAt < DateTime.Now && !a.IsCancelled && !a.IsPaid);

                PrintAppointments(filter.Apply(all).ToArray(),
                                  "Термінових і прострочених записів немає.");
            }
            else if (choice == "7")
            {
                // Дві дії, поєднані в одну: вивід на екран і запис у журнал
                AppointmentProcessor processor = new AppointmentProcessor();
                processor.Combine(
                    a => Console.WriteLine($"  {a}"),
                    a => clinic.Logger.LogInfo($"Перегляд запису #{a.Id} через меню «Фільтри»"));

                if (all.Length == 0)
                {
                    Console.WriteLine("Записів немає.");
                    continue;
                }
                processor.Execute(all);
                Console.WriteLine($"Оброблено записів: {all.Length}. Усі дії продубльовано в журнал.");
            }
            else if (choice == "8")
            {
                // Пайплайн — властивість клініки, тому зберігає умови
                // між викликами. Без Reset умови попереднього запуску
                // наклалися б на цей.
                clinic.Pipeline.Reset();

                int processed = clinic.Pipeline
                    .Filter(a => !a.IsPaid)
                    .Filter(a => !a.IsCancelled)
                    .Then(a => Console.WriteLine($"  {a}"))
                    .Execute(all);

                if (processed == 0)
                {
                    Console.WriteLine("Жоден запис не підійшов під умови.");
                }
                Console.WriteLine($"Оброблено: {processed} записів.");
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // Спільний вивід списку прийомів для підменю «Фільтри»
    static void PrintAppointments(Appointment[] list, string emptyMessage)
    {
        if (list.Length == 0)
        {
            Console.WriteLine(emptyMessage);
            return;
        }
        for (int i = 0; i < list.Length; i++)
        {
            Console.WriteLine($"  {i + 1}. {list[i]}");
        }
    }

    // ===== Задача 4 (Lab14). Підменю «Звіти» =====
    //
    // Меню нічого не рахує саме: уся робота — у ReportManager.
    // Тут лише запит параметрів, виклик потрібного звіту і вивід
    // у читабельному для людини вигляді.
    static void ReportsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Звіти ---");
            Console.WriteLine("1. Спеціальності");
            Console.WriteLine("2. Найзавантаженіший лікар");
            Console.WriteLine("3. Пацієнти з кількома візитами");
            Console.WriteLine("4. Топ-3 лікарів за виручкою");
            Console.WriteLine("5. Чи є термінові записи");
            Console.WriteLine("6. Активні спеціальності");
            Console.WriteLine("7. Виручка по місяцях");
            Console.WriteLine("8. Назад");
            string choice = ReadText("Оберіть: ");
            if (inputClosed || choice == "8" || choice == "0") return;

            if (choice == "1")
            {
                List<SpecialityReport> rows = clinic.Reports.GetSpecialityStats().ToList();
                if (rows.Count == 0)
                {
                    Console.WriteLine("Лікарів у системі ще немає, тому звіт порожній.");
                    continue;
                }
                for (int i = 0; i < rows.Count; i++)
                {
                    Console.WriteLine($"  {i + 1}. {rows[i]}");
                }
            }
            else if (choice == "2")
            {
                string name = clinic.Reports.FindBusiestDoctorName();
                if (name == null)
                    Console.WriteLine("Немає лікарів.");
                else
                    Console.WriteLine($"Найзавантаженіший лікар: {name}");
            }
            else if (choice == "3")
            {
                int? minVisits = ReadInt("Мінімальна кількість візитів: ");
                if (minVisits == null) continue;

                List<string> names = clinic.Reports.GetPatientsWithMultipleVisits(minVisits.Value).ToList();
                if (names.Count == 0)
                {
                    Console.WriteLine($"Пацієнтів із щонайменше {minVisits.Value} візитами немає.");
                    continue;
                }
                for (int i = 0; i < names.Count; i++)
                {
                    Console.WriteLine($"  {i + 1}. {names[i]}");
                }
            }
            else if (choice == "4")
            {
                List<DoctorStats> top = clinic.Reports.GetTopEarners(3).ToList();
                if (top.Count == 0)
                {
                    Console.WriteLine("Немає лікарів.");
                    continue;
                }
                for (int i = 0; i < top.Count; i++)
                {
                    Console.WriteLine($"  {i + 1}. {top[i].DoctorName} — {top[i].TotalRevenue.ToString("F2")} грн");
                }
            }
            else if (choice == "5")
            {
                Console.WriteLine(clinic.Reports.HasAnyUrgentAppointments()
                    ? "Термінові записи: Так"
                    : "Термінові записи: Ні");
            }
            else if (choice == "6")
            {
                List<Speciality> specialities = clinic.Reports.GetActiveSpecialities().ToList();
                if (specialities.Count == 0)
                {
                    Console.WriteLine("Немає жодного лікаря, тому й спеціальностей немає.");
                    continue;
                }
                for (int i = 0; i < specialities.Count; i++)
                {
                    Console.WriteLine($"  {i + 1}. {ClinicFormatter.FormatSpeciality(specialities[i])}");
                }
            }
            else if (choice == "7")
            {
                List<(int Year, int Month, decimal Total)> months =
                    clinic.Reports.GetMonthlyRevenue().ToList();

                if (months.Count == 0)
                {
                    Console.WriteLine("Жодного нескасованого прийому ще немає.");
                    continue;
                }
                for (int i = 0; i < months.Count; i++)
                {
                    // Month.ToString("D2") дає двоцифровий місяць: 05, а не 5
                    Console.WriteLine($"  {months[i].Year}/{months[i].Month.ToString("D2")} — " +
                                      $"{months[i].Total.ToString("F2")} грн");
                }
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // ===== Задача 4 (Lab12). Робота з сесією =====

    static void TryLoadSession()
    {
        if (!clinic.Session.Exists()) return;

        Console.WriteLine();
        if (!AskYesNo("Знайдено збережену сесію. Завантажити? (y/n): ")) return;

        int loaded = clinic.Session.Load(clinic);
        Console.WriteLine($"Завантажено {loaded} пацієнтів.");
        clinic.Logger.LogInfo($"Завантажено сесію: {loaded} пацієнтів");
    }

    static void TrySaveSession()
    {
        if (inputClosed) return;
        if (!AskYesNo("Зберегти сесію? (y/n): ")) return;

        clinic.Session.Save(clinic);
        Console.WriteLine("Сесію збережено.");
        clinic.Logger.LogInfo($"Сесію збережено: {clinic.Patients.Count} пацієнтів");
    }

    // Приймає і латинську y, і українську т — користувач може не перемикати розкладку
    static bool AskYesNo(string prompt)
    {
        string answer = ReadText(prompt);
        if (inputClosed || answer.Length == 0) return false;

        char first = char.ToLower(answer[0]);
        return first == 'y' || first == 'т';
    }

    // ===== Задача 1 (Lab12). Підменю «Файли» =====
    //
    // Усе, що стосується роботи з файлами, зібрано в одному місці:
    // перегляд журналу і його очищення.
    static void FilesMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Файли ---");
            Console.WriteLine("1. Останні рядки лога");
            Console.WriteLine("2. Очистити лог");
            Console.WriteLine("3. Експортувати всі звіти");
            Console.WriteLine("4. Імпорт пацієнтів з CSV");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                int? n = ReadInt("Скільки останніх рядків показати: ");
                if (n == null) continue;

                string[] lines = clinic.Logger.GetLastLines(n.Value);
                if (lines.Length == 0)
                {
                    Console.WriteLine("Журнал порожній або ще не створений.");
                    continue;
                }

                Console.WriteLine($"--- {clinic.Logger.LogPath}: останні {lines.Length} рядків ---");
                for (int i = 0; i < lines.Length; i++)
                {
                    Console.WriteLine(lines[i]);
                }
            }
            else if (choice == "2")
            {
                clinic.Logger.Clear();
                Console.WriteLine("Журнал очищено.");
            }
            else if (choice == "3")
            {
                // Задача 2 (Lab12): користувач має дізнатися, куди збережено файли
                string[] paths = clinic.Exporter.ExportAll();
                Console.WriteLine("Звіти збережено:");
                for (int i = 0; i < paths.Length; i++)
                {
                    Console.WriteLine($"  {i + 1}. {paths[i]}");
                }
                clinic.Logger.LogInfo($"Експортовано звітів: {paths.Length}");
            }
            else if (choice == "4")
            {
                // Задача 3 (Lab12): імпорт не зупиняється на першій помилці,
                // тому користувач одразу бачить повний перелік проблемних рядків
                string filePath = ReadText("Шлях до CSV-файлу: ");
                if (inputClosed) return;

                ImportResult result = CsvImporter.ImportPatients(clinic, filePath);
                result.Print();
                clinic.Logger.LogInfo($"Імпорт з «{filePath}»: додано {result.Imported}, пропущено {result.Skipped}");
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // ===== Задача 5 (Lab11). Початкові плани лікування =====
    // Останній план навмисно складено з помилками, щоб одразу було видно,
    // що валідатор справді працює: порожній діагноз, від'ємна вартість
    // і нульова тривалість не дають плану потрапити у сховище.
    static void SeedTreatmentPlans()
    {
        Console.WriteLine();
        Console.WriteLine("=== Плани лікування: перевірка за атрибутами ===");

        clinic.TreatmentPlans.Add(new TreatmentPlan(2, "Гіпертонія, стадія I", 30, 4500m));

        TreatmentPlan second = new TreatmentPlan(3, "Реабілітація після перелому", 45, 7800m);
        second.Description = "Лікувальна фізкультура двічі на тиждень.";
        clinic.TreatmentPlans.Add(second);

        // Навмисно некоректний план
        TreatmentPlan broken = new TreatmentPlan();
        broken.PatientId = 0;          // порушує [MinValue(1)]
        broken.Diagnosis = "   ";      // порушує [Required] — самі пробіли
        broken.DurationDays = 0;       // порушує [MinValue(1)]
        broken.Cost = -100m;           // порушує [MinValue(0)]
        clinic.TreatmentPlans.Add(broken);

        Console.WriteLine($"Успішно додано планів: {clinic.TreatmentPlans.Count} із 3 спроб.");
        Console.WriteLine();
    }

    // ===== Задача 5 (Lab11). Підменю «Плани лікування» =====
    //
    // Меню показує всі три можливості, які дала рефлексія:
    //   - форма введення будується автоматично за метаданими типу;
    //   - перевірка полів іде за атрибутами, а не за жорстким кодом;
    //   - будову типу можна показати, не створюючи жодного об'єкта.
    static void TreatmentPlansMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine($"--- Плани лікування ({clinic.TreatmentPlans.Count}) ---");
            Console.WriteLine("1. Показати всі");
            Console.WriteLine("2. Додати через автоматичну форму");
            Console.WriteLine("3. Будова типу TreatmentPlan (рефлексія)");
            Console.WriteLine("4. Перевірити план валідатором");
            Console.WriteLine("5. Змінити стан плану");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                clinic.TreatmentPlans.DisplayAll();
            }
            else if (choice == "2")
            {
                // FormBuilder сам питає значення кожного поля з відкритим
                // сеттером; Id і Status він не питає, бо вони лише для читання
                TreatmentPlan plan = FormBuilder.Build<TreatmentPlan>();

                // Додавання не гарантоване: менеджер спершу проганяє план
                // через ModelValidator і відхиляє невалідний
                clinic.TreatmentPlans.Add(plan);
            }
            else if (choice == "3")
            {
                // Об'єкт не створюється — передається лише сам тип
                ModelValidator.PrintInfo(typeof(TreatmentPlan));
            }
            else if (choice == "4")
            {
                int? id = ReadInt("ID плану: ");
                if (id == null) continue;

                TreatmentPlan plan = clinic.TreatmentPlans.GetById(id.Value);
                if (plan == null)
                {
                    Console.WriteLine($"План з ID {id.Value} не знайдено.");
                    continue;
                }

                Console.WriteLine(plan);
                ValidationResult result = ModelValidator.Validate(plan);
                result.Display($"Перевірка плану [{plan.Id}]");
            }
            else if (choice == "5")
            {
                int? id = ReadInt("ID плану: ");
                if (id == null) continue;

                TreatmentPlan plan = clinic.TreatmentPlans.GetById(id.Value);
                if (plan == null)
                {
                    Console.WriteLine($"План з ID {id.Value} не знайдено.");
                    continue;
                }

                Console.WriteLine($"Поточний стан: {plan.Status}");
                Console.WriteLine("1. Активувати  2. Завершити  3. Скасувати");
                string action = ReadText("Дія: ");
                if (inputClosed) return;

                bool changed;
                string actionName;
                if (action == "1") { changed = clinic.TreatmentPlans.Activate(id.Value); actionName = "активувати"; }
                else if (action == "2") { changed = clinic.TreatmentPlans.Complete(id.Value); actionName = "завершити"; }
                else if (action == "3") { changed = clinic.TreatmentPlans.Cancel(id.Value); actionName = "скасувати"; }
                else { Console.WriteLine("Невідома дія."); continue; }

                // Недопустимий перехід — не аварія: просто повідомляємо про це
                if (changed)
                {
                    Console.WriteLine($"Готово. Новий стан: {plan.Status}");
                }
                else
                {
                    Console.WriteLine($"Неможливо {actionName}: план у стані {plan.Status}.");
                }
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // ===== Задача 5 (Lab10). Підменю «Аналітика» =====
    //
    // Усі п'ять звітів працюють з тими самими даними — різниця лише в тому,
    // яким правилом їх упорядковано: природним порядком самого типу
    // (List.Sort() без параметрів) чи окремим компаратором (List.Sort(comparer)).
    static void AnalyticsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Аналітика ---");
            Console.WriteLine("1. Лікарі за навантаженням (природний порядок)");
            Console.WriteLine("2. Лікарі за виручкою");
            Console.WriteLine("3. Лікарі за алфавітом");
            Console.WriteLine("4. Лікарі за датою останнього прийому");
            Console.WriteLine("5. Пацієнти: за активністю та за витратами");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                List<DoctorStats> stats = CollectDoctorStats(clinic);
                // Sort() без параметрів використовує CompareTo самого DoctorStats
                stats.Sort();
                PrintReport("Лікарі за навантаженням", stats);
            }
            else if (choice == "2")
            {
                List<DoctorStats> stats = CollectDoctorStats(clinic);
                stats.Sort(new DoctorByRevenueComparer());
                PrintReport("Лікарі за виручкою", stats);
            }
            else if (choice == "3")
            {
                List<DoctorStats> stats = CollectDoctorStats(clinic);
                stats.Sort(new DoctorByNameComparer());
                PrintReport("Лікарі за алфавітом", stats);
            }
            else if (choice == "4")
            {
                List<DoctorStats> stats = CollectDoctorStats(clinic);
                stats.Sort(new DoctorByLastAppointmentComparer());
                PrintReport("Лікарі за датою останнього прийому", stats);
            }
            else if (choice == "5")
            {
                List<PatientStats> stats = CollectPatientStats(clinic);

                stats.Sort();                                  // природний порядок: найактивніший перший
                PrintReport("Пацієнти за активністю", stats);

                stats.Sort(new PatientBySpendingComparer());    // той самий список, інше правило
                PrintReport("Пацієнти за витратами", stats);
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // Ліниву послідовність не можна відсортувати напряму: сортування
    // вимагає всіх елементів одразу. Тому перед Sort() перебираємо
    // ітератор циклом foreach і збираємо результат у список.
    static List<DoctorStats> CollectDoctorStats(Clinic clinic)
    {
        List<DoctorStats> result = new List<DoctorStats>();
        foreach (DoctorStats stats in clinic.Analytics.ComputeDoctorStats())
        {
            result.Add(stats);
        }
        return result;
    }

    static List<PatientStats> CollectPatientStats(Clinic clinic)
    {
        List<PatientStats> result = new List<PatientStats>();
        foreach (PatientStats stats in clinic.Analytics.ComputePatientStats())
        {
            result.Add(stats);
        }
        return result;
    }

    // Спільний вивід звіту: нумерований список з підсумком
    static void PrintReport<T>(string title, List<T> rows)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {title} ===");
        if (rows.Count == 0)
        {
            Console.WriteLine("Даних немає.");
            return;
        }
        for (int i = 0; i < rows.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {rows[i]}");
        }
        Console.WriteLine($"Усього рядків: {rows.Count}");
    }

    // ===== Задача 4 (Lab09). Демонстрація Repository<T> =====
    // Один і той самий клас обслуговує різні сутності клініки: різниця
    // лише в тому, який тип підставлено замість T. Обидва типи підписали
    // IIdentifiable, тому обмеження where T : IIdentifiable виконано.
    static void DemoRepository()
    {
        Console.WriteLine();
        Console.WriteLine("=== Repository<T>: узагальнений CRUD з обмеженням типу ===");

        Repository<Patient> patientRepo = new Repository<Patient>();
        foreach (Patient patient in clinic.Patients.GetAll())
        {
            patientRepo.Add(patient);
        }
        Console.WriteLine($"У сховищі пацієнтів: {patientRepo.Count}");

        Repository<Doctor> doctorRepo = new Repository<Doctor>();
        foreach (Doctor doctor in clinic.Doctors.GetAll())
        {
            doctorRepo.Add(doctor);
        }
        Console.WriteLine($"У сховищі лікарів: {doctorRepo.Count}");

        // Пошук за ідентифікатором: сховище знає про Id лише завдяки обмеженню
        Patient found = patientRepo.GetById(2);
        Console.WriteLine($"GetById(2) у сховищі пацієнтів: {(found != null ? found.FullName : "не знайдено")}");

        // Неіснуючий Id — звичайний результат пошуку, а не помилка
        Patient missing = patientRepo.GetById(999);
        Console.WriteLine($"GetById(999): {(missing != null ? missing.FullName : "не знайдено (повернуто null)")}");

        // Повторне додавання того самого елемента відхиляється
        if (found != null)
        {
            Console.WriteLine($"Повторне Add того самого пацієнта: {patientRepo.Add(found)}");
        }

        // Видалення повідомляє, чи справді щось прибрано
        Console.WriteLine($"Remove(2): {patientRepo.Remove(2)} | Remove(2) вдруге: {patientRepo.Remove(2)}");
        Console.WriteLine($"Лишилось у сховищі пацієнтів: {patientRepo.Count}");

        Doctor firstDoctor = doctorRepo.GetById(1);
        Console.WriteLine($"Лікар з Id 1: {(firstDoctor != null ? firstDoctor.FullName : "не знайдено")}");
        Console.WriteLine();
    }

    // ===== Задача 3 (Lab09). Підменю «Черга» =====
    // Меню працює з узагальненою чергою WaitingQueue<Patient>, яка живе в клініці.
    // Порожня черга — звичайна робоча ситуація, а не аварія: черга кидає
    // InvalidOperationException, а меню ловить його і показує повідомлення,
    // після чого програма спокійно працює далі.
    static void WaitingRoomMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine($"--- Черга очікування ({clinic.WaitingRoom.Count} у черзі) ---");
            Console.WriteLine("1. Поставити пацієнта в чергу");
            Console.WriteLine("2. Прийняти першого");
            Console.WriteLine("3. Хто перший?");
            Console.WriteLine("4. Показати всю чергу");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                int? id = ReadInt("ID пацієнта: ");
                if (id == null) continue;

                Patient patient = clinic.Patients.FindById(id.Value);
                if (patient == null)
                {
                    Console.WriteLine($"Пацієнта з ID {id.Value} не знайдено.");
                    continue;
                }
                if (clinic.WaitingRoom.Contains(patient))
                {
                    Console.WriteLine($"{patient.FullName} уже стоїть у черзі.");
                    continue;
                }

                clinic.WaitingRoom.Enqueue(patient);
                Console.WriteLine($"{patient.FullName} став(ла) у чергу. Усього в черзі: {clinic.WaitingRoom.Count}.");
            }
            else if (choice == "2")
            {
                // Виклик загорнуто в try/catch: на порожній черзі
                // показуємо повідомлення, а не падаємо
                try
                {
                    Patient patient = clinic.WaitingRoom.Dequeue();
                    Console.WriteLine($"Приймаємо: {patient.FullName}. Залишилось у черзі: {clinic.WaitingRoom.Count}.");
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"Не вдалося: {ex.Message}");
                }
            }
            else if (choice == "3")
            {
                try
                {
                    Patient patient = clinic.WaitingRoom.Peek();
                    Console.WriteLine($"Перший у черзі: {patient.FullName} (з черги не знімається).");
                }
                catch (InvalidOperationException ex)
                {
                    Console.WriteLine($"Не вдалося: {ex.Message}");
                }
            }
            else if (choice == "4")
            {
                Patient[] queue = clinic.WaitingRoom.ToArray();
                if (queue.Length == 0)
                {
                    Console.WriteLine("Черга порожня.");
                    continue;
                }
                Console.WriteLine($"У черзі {queue.Length} пацієнт(ів), у порядку обслуговування:");
                for (int i = 0; i < queue.Length; i++)
                {
                    Console.WriteLine($"  {i + 1}. {queue[i].FullName} (ID {queue[i].Id})");
                }
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // ===== Підменю «Пацієнти» =====
    static void PatientsMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Пацієнти ---");
            Console.WriteLine("1. Показати всіх");
            Console.WriteLine("2. Додати");
            Console.WriteLine("3. Знайти за ім'ям");
            Console.WriteLine("4. Видалити");
            Console.WriteLine("5. Статистика");
            Console.WriteLine("6. Пацієнт за номером у списку (індексатор)");
            Console.WriteLine("7. Знайти за ID");
            Console.WriteLine("8. Знайти за групою крові");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                clinic.Patients.DisplayAll();
            }
            else if (choice == "2")
            {
                string firstName = ReadText("Ім'я: ");
                string lastName = ReadText("Прізвище: ");
                DateTime? dob = ReadDate("Дата народження (дд.мм.рррр): ");
                if (dob == null) continue;
                BloodType? bloodType = ReadEnum<BloodType>("Оберіть групу крові:");
                if (bloodType == null) continue;
                string phone = ReadText("Телефон: ");
                string email = ReadText("Email (можна пропустити): ");

                // Задача 4: дані вводить користувач, тому виняток із валідатора —
                // очікувана ситуація. Перехоплюємо його і продовжуємо роботу.
                try
                {
                    Patient patient = new Patient(firstName, lastName, dob.Value, bloodType.Value, phone);
                    patient.Email = email;
                    // Задача 2 (Lab13): ручного логування тут більше немає —
                    // PatientManager сам підніме подію PatientAdded
                    clinic.Patients.Add(patient);
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    Console.WriteLine("Помилка: " + ex.Message);
                    clinic.Logger.LogWarning("Помилка введення (пацієнт): " + ex.Message);
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine("Помилка: " + ex.Message);
                    clinic.Logger.LogWarning("Помилка введення (пацієнт): " + ex.Message);
                }
            }
            else if (choice == "3")
            {
                string query = ReadText("Введіть ім'я або прізвище: ");
                Patient[] found = clinic.Patients.FindByName(query);
                if (found.Length == 0) Console.WriteLine("Нікого не знайдено.");
                for (int i = 0; i < found.Length; i++) Console.WriteLine(found[i]);
            }
            else if (choice == "4")
            {
                int? id = ReadInt("ID пацієнта: ");
                if (id == null) continue;
                if (clinic.Patients.Remove(id.Value))
                    Console.WriteLine("Пацієнта видалено.");
                else
                    Console.WriteLine("Пацієнта з таким ID не знайдено.");
            }
            else if (choice == "5")
            {
                clinic.Patients.DisplayStats();
            }
            else if (choice == "6")
            {
                int? index = ReadInt($"Номер у списку (0 - {clinic.Patients.Count - 1}): ");
                if (index == null) continue;
                Patient patient = clinic.Patients[index.Value];
                Console.WriteLine(patient != null ? patient.ToString() : "Пацієнта з таким номером немає.");
            }
            else if (choice == "7")
            {
                int? id = ReadInt("ID пацієнта: ");
                if (id == null) continue;
                Patient patient;
                if (clinic.Patients.TryFindById(id.Value, out patient))
                    Console.WriteLine(patient);
                else
                    Console.WriteLine("Пацієнта з таким ID не знайдено.");
            }
            else if (choice == "8")
            {
                BloodType? bloodType = ReadEnum<BloodType>("Оберіть групу крові:");
                if (bloodType == null) continue;
                Patient[] found = clinic.Patients.FindByBloodType(bloodType.Value);
                if (found.Length == 0) Console.WriteLine("Пацієнтів з такою групою крові немає.");
                for (int i = 0; i < found.Length; i++) Console.WriteLine(found[i]);
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // ===== Підменю «Лікарі» =====
    static void DoctorsMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Лікарі ---");
            Console.WriteLine("1. Показати всіх");
            Console.WriteLine("2. Додати");
            Console.WriteLine("3. Знайти за спеціальністю (текст)");
            Console.WriteLine("4. Видалити");
            Console.WriteLine("5. Вільні години лікаря");
            Console.WriteLine("6. Статистика");
            Console.WriteLine("7. Лікар за номером у списку (індексатор)");
            Console.WriteLine("8. Знайти за спеціальністю (зі списку)");
            Console.WriteLine("9. Знайти за ID");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                clinic.Doctors.DisplayAll();
            }
            else if (choice == "2")
            {
                AddDoctorFromConsole();
            }
            else if (choice == "3")
            {
                string query = ReadText("Спеціальність (частина назви): ");
                Doctor[] found = clinic.Doctors.FindBySpeciality(query);
                if (found.Length == 0) Console.WriteLine("Лікарів не знайдено.");
                for (int i = 0; i < found.Length; i++) Console.WriteLine(found[i]);
            }
            else if (choice == "4")
            {
                int? id = ReadInt("ID лікаря: ");
                if (id == null) continue;
                if (clinic.Doctors.Remove(id.Value))
                    Console.WriteLine("Лікаря видалено.");
                else
                    Console.WriteLine("Лікаря з таким ID не знайдено.");
            }
            else if (choice == "5")
            {
                ShowDoctorSlots();
            }
            else if (choice == "6")
            {
                clinic.Doctors.DisplayStats();
            }
            else if (choice == "7")
            {
                int? index = ReadInt($"Номер у списку (0 - {clinic.Doctors.Count - 1}): ");
                if (index == null) continue;
                Doctor doctor = clinic.Doctors[index.Value];
                Console.WriteLine(doctor != null ? doctor.ToString() : "Лікаря з таким номером немає.");
            }
            else if (choice == "8")
            {
                Speciality? speciality = ReadEnum<Speciality>("Оберіть спеціальність:");
                if (speciality == null) continue;
                Doctor[] found = clinic.Doctors.FindBySpeciality(speciality.Value);
                if (found.Length == 0) Console.WriteLine("Лікарів такої спеціальності немає.");
                for (int i = 0; i < found.Length; i++) Console.WriteLine(found[i]);
            }
            else if (choice == "9")
            {
                int? id = ReadInt("ID лікаря: ");
                if (id == null) continue;
                Doctor doctor;
                if (clinic.Doctors.TryFindById(id.Value, out doctor))
                    Console.WriteLine(doctor);
                else
                    Console.WriteLine("Лікаря з таким ID не знайдено.");
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    static void AddDoctorFromConsole()
    {
        string firstName = ReadText("Ім'я: ");
        string lastName = ReadText("Прізвище: ");
        Speciality? speciality = ReadEnum<Speciality>("Оберіть спеціальність:");
        if (speciality == null) return;
        string license = ReadText("Номер ліцензії: ");
        string phone = ReadText("Телефон: ");
        int? start = ReadInt("Година початку роботи (0-23): ");
        if (start == null) return;
        int? end = ReadInt("Година кінця роботи (0-23): ");
        if (end == null) return;

        // Задача 4: створення лікаря разом із графіком — в одному try/catch
        try
        {
            Doctor doctor = new Doctor(firstName, lastName, speciality.Value, license, phone);
            doctor.Schedule = new WorkSchedule(start.Value, end.Value);
            clinic.Doctors.Add(doctor);
            clinic.Logger.LogInfo($"Додано лікаря #{doctor.Id}: {doctor.FullName}");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
            clinic.Logger.LogWarning("Помилка введення (лікар): " + ex.Message);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
            clinic.Logger.LogWarning("Помилка введення (лікар): " + ex.Message);
        }
    }


    // ===== Підменю «Записи» =====
    static void AppointmentsMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Записи ---");
            Console.WriteLine("1. Показати всі");
            Console.WriteLine("2. Записати пацієнта до лікаря");
            Console.WriteLine("3. Скасувати запис");
            Console.WriteLine("4. Завершити прийом");
            Console.WriteLine("5. Записи пацієнта");
            Console.WriteLine("6. Записи лікаря");
            Console.WriteLine("7. Майбутні записи");
            Console.WriteLine("8. Скасувати всі записи пацієнта");
            Console.WriteLine("9. За типом прийому");
            Console.WriteLine("10. Записи на дату (рік, місяць, день)");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                clinic.Appointments.DisplayList(clinic.Appointments.GetAll());
            }
            else if (choice == "2")
            {
                clinic.Patients.DisplayAll();
                int? patientId = ReadInt("ID пацієнта: ");
                if (patientId == null) continue;
                clinic.Doctors.DisplayAll();
                int? doctorId = ReadInt("ID лікаря: ");
                if (doctorId == null) continue;
                DateTime? date = ReadDate("Дата (дд.мм.рррр): ");
                if (date == null) continue;
                int? hour = ReadInt("Година (0-23): ");
                if (hour == null) continue;
                if (hour.Value < 0 || hour.Value > 23)
                {
                    Console.WriteLine("Година має бути від 0 до 23.");
                    continue;
                }
                int? duration = ReadInt("Тривалість у хвилинах (напр. 30): ");
                if (duration == null) continue;

                // Задача 4: тривалість <= 0 кине виняток із сеттера Appointment
                try
                {
                    // Задача 2 (Lab13): успішний запис логує підписник.
                    // У журналі лишається тільки те, що подією не покрите, —
                    // невдала спроба.
                    bool booked = clinic.Appointments.Book(patientId.Value, doctorId.Value,
                                                           date.Value.AddHours(hour.Value), duration.Value);
                    if (!booked)
                        clinic.Logger.LogWarning($"Запис не створено: пацієнт #{patientId.Value} або лікар #{doctorId.Value} не існує");
                }
                catch (ArgumentOutOfRangeException ex)
                {
                    Console.WriteLine("Помилка: " + ex.Message);
                    clinic.Logger.LogWarning("Помилка введення (запис): " + ex.Message);
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine("Помилка: " + ex.Message);
                    clinic.Logger.LogWarning("Помилка введення (запис): " + ex.Message);
                }
            }
            else if (choice == "3")
            {
                int? id = ReadInt("ID запису: ");
                if (id == null) continue;
                string reason = ReadText("Причина (можна пропустити): ");
                if (clinic.Appointments.Cancel(id.Value, reason))
                {
                    Console.WriteLine("Запис скасовано.");
                }
                else
                {
                    Console.WriteLine("Неможливо: запис не знайдено або він уже не Scheduled.");
                    clinic.Logger.LogWarning($"Не вдалося скасувати запис #{id.Value}");
                }
            }
            else if (choice == "4")
            {
                int? id = ReadInt("ID запису: ");
                if (id == null) continue;
                if (clinic.Appointments.Complete(id.Value))
                {
                    Console.WriteLine("Прийом завершено.");
                }
                else
                {
                    Console.WriteLine("Неможливо: запис не знайдено або він уже не Scheduled.");
                    clinic.Logger.LogWarning($"Не вдалося завершити запис #{id.Value}");
                }
            }
            else if (choice == "5")
            {
                int? id = ReadInt("ID пацієнта: ");
                if (id == null) continue;
                clinic.Appointments.DisplayList(clinic.Appointments.GetByPatient(id.Value));
            }
            else if (choice == "6")
            {
                int? id = ReadInt("ID лікаря: ");
                if (id == null) continue;
                clinic.Appointments.DisplayList(clinic.Appointments.GetByDoctor(id.Value));
            }
            else if (choice == "7")
            {
                clinic.Appointments.DisplayList(clinic.Appointments.GetUpcoming());
            }
            else if (choice == "8")
            {
                CancelAllForPatient();
            }
            else if (choice == "9")
            {
                ShowAppointmentsByType();
            }
            else if (choice == "10")
            {
                int? year = ReadInt("Рік: ");
                if (year == null) continue;
                int? month = ReadInt("Місяць: ");
                if (month == null) continue;
                int? day = ReadInt("День: ");
                if (day == null) continue;
                if (year.Value < 1 || year.Value > 9999 || month.Value < 1 || month.Value > 12 ||
                    day.Value < 1 || day.Value > DateTime.DaysInMonth(year.Value, month.Value))
                {
                    Console.WriteLine("Некоректна дата.");
                    continue;
                }
                clinic.Appointments.DisplayList(clinic.Appointments.GetByDate(year.Value, month.Value, day.Value));
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    // ===== Підменю «Медична картка» =====
    static void MedicalRecordsMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Медична картка ---");
            Console.WriteLine("1. Картка пацієнта");
            Console.WriteLine("2. Усі записи пацієнта");
            Console.WriteLine("3. Додати діагноз");
            Console.WriteLine("4. Додати аналіз");
            Console.WriteLine("5. Додати рецепт");
            Console.WriteLine("6. Записи лікаря");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                int? patientId = ReadInt("ID пацієнта: ");
                if (patientId == null) continue;
                clinic.MedicalRecords.DisplayPatientSummary(patientId.Value);
            }
            else if (choice == "2")
            {
                int? patientId = ReadInt("ID пацієнта: ");
                if (patientId == null) continue;
                // Масив MedicalRecord[] містить різні типи, а виводить себе кожен сам
                clinic.MedicalRecords.DisplayList(clinic.MedicalRecords.GetByPatient(patientId.Value));
            }
            else if (choice == "3")
            {
                AddDiagnosisFromConsole();
            }
            else if (choice == "4")
            {
                AddLabResultFromConsole();
            }
            else if (choice == "5")
            {
                AddPrescriptionFromConsole();
            }
            else if (choice == "6")
            {
                int? doctorId = ReadInt("ID лікаря: ");
                if (doctorId == null) continue;
                clinic.MedicalRecords.DisplayList(clinic.MedicalRecords.GetByDoctor(doctorId.Value));
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    static void AddDiagnosisFromConsole()
    {
        int? patientId = ReadInt("ID пацієнта: ");
        if (patientId == null) return;
        int? doctorId = ReadInt("ID лікаря: ");
        if (doctorId == null) return;
        string code = ReadText("Код діагнозу (напр. I10): ");
        string description = ReadText("Опис діагнозу: ");
        string chronic = ReadText("Хронічне? (так/ні): ");

        try
        {
            clinic.MedicalRecords.Add(new Diagnosis(patientId.Value, doctorId.Value, DateTime.Today,
                code, description, chronic.ToLower() == "так"));
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
    }

    static void AddLabResultFromConsole()
    {
        int? patientId = ReadInt("ID пацієнта: ");
        if (patientId == null) return;
        int? doctorId = ReadInt("ID лікаря: ");
        if (doctorId == null) return;
        string testName = ReadText("Назва аналізу: ");

        Console.Write("Значення: ");
        string valueText = ReadText("");
        double value;
        if (!double.TryParse(valueText, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
        {
            if (!inputClosed) Console.WriteLine("Потрібно ввести число (роздільник — крапка).");
            return;
        }

        string unit = ReadText("Одиниця виміру: ");
        string range = ReadText("Норма (напр. 120–160): ");
        string normal = ReadText("У нормі? (так/ні): ");

        try
        {
            clinic.MedicalRecords.Add(new LabResult(patientId.Value, doctorId.Value, DateTime.Today,
                testName, value, unit, range, normal.ToLower() == "так"));
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
    }

    static void AddPrescriptionFromConsole()
    {
        int? patientId = ReadInt("ID пацієнта: ");
        if (patientId == null) return;
        int? doctorId = ReadInt("ID лікаря: ");
        if (doctorId == null) return;
        string medication = ReadText("Назва препарату: ");
        string dosage = ReadText("Дозування (напр. 10 мг): ");
        int? duration = ReadInt("Тривалість курсу, днів: ");
        if (duration == null) return;
        string instructions = ReadText("Вказівки (можна пропустити): ");

        try
        {
            clinic.MedicalRecords.Add(new Prescription(patientId.Value, doctorId.Value, DateTime.Today,
                medication, dosage, duration.Value, instructions));
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
    }

    // ===== Задача 3-4. Вільні години лікаря через контракт ISchedulable =====
    static void ShowDoctorSlots()
    {
        clinic.Doctors.DisplayAll();
        int? doctorId = ReadInt("ID лікаря: ");
        if (doctorId == null) return;

        Doctor doctor = clinic.Doctors.FindById(doctorId.Value);
        if (doctor == null)
        {
            Console.WriteLine("Лікаря з таким ID не знайдено.");
            return;
        }

        DateTime? date = ReadDate("Дата (дд.мм.рррр, Enter — завтра): ", true);
        if (date == null) return;

        int? slotCount = ReadInt("Скільки слотів показати: ");
        if (slotCount == null) return;

        // Змінна оголошена типом контракту: далі код бачить не лікаря,
        // а «щось, у чого є розклад»
        ISchedulable schedulable = doctor;

        try
        {
            DateTime[] slots = schedulable.GetAvailableSlots(date.Value, slotCount.Value);
            Console.WriteLine($"Вільні години: {doctor.FullName}, {date.Value.ToString("dd.MM.yyyy")}");
            if (slots.Length == 0)
            {
                Console.WriteLine("  слотів немає");
            }
            for (int i = 0; i < slots.Length; i++)
            {
                Console.WriteLine($"  {slots[i].ToString("HH:mm")}");
            }
            Console.WriteLine($"Чи приймає о {date.Value.AddHours(12).ToString("HH:mm")}? " +
                              $"{schedulable.CanSchedule(date.Value.AddHours(12))}");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            Console.WriteLine("Помилка: " + ex.Message);
        }
    }

    // ===== Задача 2-4. Групове скасування через контракт ICancellable =====
    static void CancelAllForPatient()
    {
        int? patientId = ReadInt("ID пацієнта: ");
        if (patientId == null) return;
        string reason = ReadText("Причина (можна пропустити): ");

        Appointment[] appointments = clinic.Appointments.GetByPatient(patientId.Value);

        // Передаємо масив контрактів: CancelAll не знає, що це прийоми
        ICancellable[] items = new ICancellable[appointments.Length];
        for (int i = 0; i < appointments.Length; i++)
        {
            items[i] = appointments[i];
        }

        int cancelled = clinic.Appointments.CancelAll(items, reason);
        Console.WriteLine($"Скасовано записів: {cancelled} з {items.Length}");
    }

    // ===== Задача 4. Підменю «Рахунки» =====
    static void BillingMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("--- Рахунки ---");
            Console.WriteLine("1. Усі рахунки");
            Console.WriteLine("2. Неоплачені рахунки");
            Console.WriteLine("3. Оплатити запис");
            Console.WriteLine("4. Звіт по оплатах");
            Console.WriteLine("5. Борг пацієнта");
            Console.WriteLine("0. Назад");
            string choice = ReadText("Ваш вибір: ");
            if (inputClosed || choice == "0") return;

            if (choice == "1")
            {
                clinic.Billing.DisplayAllPayables();
            }
            else if (choice == "2")
            {
                clinic.Billing.DisplayUnpaid();
            }
            else if (choice == "3")
            {
                clinic.Appointments.DisplayList(clinic.Appointments.GetAll());
                int? id = ReadInt("Номер запису: ");
                if (id == null) continue;
                if (clinic.Billing.Pay(id.Value))
                {
                    Console.WriteLine("Запис оплачено.");
                }
                else
                {
                    Console.WriteLine("Неможливо: запису немає, він уже оплачений або скасований.");
                    clinic.Logger.LogWarning($"Не вдалося оплатити запис #{id.Value}");
                }
            }
            else if (choice == "4")
            {
                clinic.Billing.DisplayReport();
            }
            else if (choice == "5")
            {
                int? patientId = ReadInt("ID пацієнта: ");
                if (patientId == null) continue;
                clinic.Billing.DisplayPatientDebt(patientId.Value);
            }
            else
            {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    static void ScheduleMenu()
    {
        DateTime? date = ReadDate("Дата (дд.мм.рррр, Enter — завтра): ", true);
        if (date == null) return;
        clinic.DisplaySchedule(date.Value);
    }

    // ===== Допоміжні методи вводу =====
    static string ReadText(string prompt)
    {
        Console.Write(prompt);
        string line = Console.ReadLine();
        if (line == null)
        {
            inputClosed = true;   // ввід закінчився — меню завершиться
            return "";
        }
        return line.Trim();
    }

    static int? ReadInt(string prompt)
    {
        string text = ReadText(prompt);
        int value;
        if (int.TryParse(text, out value)) return value;
        if (!inputClosed) Console.WriteLine("Потрібно ввести ціле число.");
        return null;
    }

    static DateTime? ReadDate(string prompt, bool emptyMeansTomorrow = false)
    {
        string text = ReadText(prompt);
        if (text.Length == 0 && emptyMeansTomorrow && !inputClosed) return DateTime.Today.AddDays(1);
        DateTime value;
        if (DateTime.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            return value;
        if (!inputClosed) Console.WriteLine("Некоректна дата. Формат: дд.мм.рррр");
        return null;
    }

    // Вибір значення перерахування зі списку
    static T? ReadEnum<T>(string title) where T : struct, Enum
    {
        T[] values = (T[])Enum.GetValues(typeof(T));
        Console.WriteLine(title);
        for (int i = 0; i < values.Length; i++)
        {
            Console.WriteLine($"  {i + 1}. {values[i]}");
        }
        int? choice = ReadInt("Номер: ");
        if (choice == null) return null;
        if (choice.Value < 1 || choice.Value > values.Length)
        {
            Console.WriteLine("Некоректний номер.");
            return null;
        }
        return values[choice.Value - 1];
    }
}
