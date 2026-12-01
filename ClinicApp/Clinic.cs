using System;
using ClinicApp.Managers;
using ClinicApp.Models;
using ClinicApp.Utils;

namespace ClinicApp;

// Задача 7. Клініка — оркестратор, що об'єднує три менеджери під одним дахом
public class Clinic
{
    public string Name { get; set; }

    public PatientManager Patients { get; }
    public DoctorManager Doctors { get; }
    public AppointmentManager Appointments { get; }

    // Задача 4: клініка отримує ще один менеджер — медичних записів
    public MedicalRecordManager MedicalRecords { get; }

    // Задача 4: менеджер рахунків; працює поверх менеджера записів
    public BillingManager Billing { get; }

    // Задача 3 (Lab09): жива черга очікування в реєстратурі.
    // Тип підставляється один раз — WaitingQueue<Patient>, і далі компілятор
    // сам стежить, щоб у чергу потрапляли лише пацієнти.
    public WaitingQueue<Patient> WaitingRoom { get; }

    // Задача 4 (Lab10): аналітичний модуль. Власних даних не має —
    // читає записи, лікарів і пацієнтів через уже створені менеджери.
    public AnalyticsManager Analytics { get; }

    // Задача 5 (Lab11): плани лікування. Менеджер сам перевіряє кожен план
    // через ModelValidator, тому в клініку потрапляють лише коректні записи.
    public TreatmentPlanManager TreatmentPlans { get; }

    // Задача 1 (Lab12): журнал подій. Один екземпляр на всю клініку —
    // усі частини програми пишуть в один і той самий файл.
    public ClinicLogger Logger { get; }

    // Задача 2 (Lab12): експорт звітів у файли. Отримує саму клініку,
    // тому має доступ до всіх менеджерів і складає звіт з актуальних даних.
    public ClinicExporter Exporter { get; }

    // Задача 4 (Lab12): збереження картотеки між запусками програми.
    public SessionManager Session { get; }

    // Задача 3 (Lab13): генератор паспортів пацієнтів. Працює лише як
    // підписник — жоден менеджер про нього не знає.
    public PatientPassportWriter Passport { get; }

    // Задача 4 (Lab13): статистика подій за сеанс. Отримує клініку,
    // бо реагуючи на скасування, заглядає в чергу очікування.
    public SessionEventTracker Tracker { get; }

    // Задача 4 (Lab14): звіти через LINQ. Джерела даних ті самі, що
    // й в аналітики, — три менеджери.
    public ReportManager Reports { get; }

    // Задача 6 (Lab15): фасад «фільтр -> дія». Живе разом із клінікою,
    // тому між запусками його треба очищати через Reset().
    public AppointmentPipeline Pipeline { get; }

    public Clinic(string name)
    {
        Name = name;
        // Порядок важливий: AppointmentManager отримує вже створені менеджери
        Patients = new PatientManager();
        Doctors = new DoctorManager();
        Appointments = new AppointmentManager(Patients, Doctors);
        MedicalRecords = new MedicalRecordManager();
        Billing = new BillingManager(Appointments);
        WaitingRoom = new WaitingQueue<Patient>();
        Analytics = new AnalyticsManager(Appointments, Doctors, Patients);
        TreatmentPlans = new TreatmentPlanManager();
        Logger = new ClinicLogger();
        // this передається останнім: на цей момент усі менеджери вже створені
        Exporter = new ClinicExporter(this);
        Session = new SessionManager();
        Passport = new PatientPassportWriter(this);
        Tracker = new SessionEventTracker(this);
        Reports = new ReportManager(Appointments, Doctors, Patients);
        Pipeline = new AppointmentPipeline();

        // Задача 2 (Lab13): підписка — остання дія конструктора.
        // Раніше неможливо: менеджери й журнал ще не створені.
        SubscribeEvents();
    }

    // ===== Задача 2 (Lab13). Єдине місце, де збираються всі підписки =====
    //
    // Клініка — оркестратор: вона знає про всі менеджери й вирішує, хто
    // на що підписаний. Менеджери між собою не знайомі й нічого не знають
    // про журнал, а Program.cs більше не зобов'язаний нічого логувати.
    private void SubscribeEvents()
    {
        Patients.PatientAdded += Logger.OnPatientAdded;

        Appointments.AppointmentBooked += Logger.OnAppointmentBooked;
        Appointments.UrgentAppointmentBooked += Logger.OnUrgentAppointmentBooked;
        Appointments.AppointmentCancelled += Logger.OnAppointmentCancelled;
        Appointments.AppointmentCompleted += Logger.OnAppointmentCompleted;

        Billing.PaymentReceived += Logger.OnPaymentReceived;

        TreatmentPlans.PlanCompleted += Logger.OnPlanCompleted;

        // Задача 3 (Lab13): другий слухач на вже наявні події.
        // Одна подія може мати скільки завгодно підписників, і вони
        // нічого не знають один про одного.
        Patients.PatientAdded += Passport.OnPatientAdded;
        Appointments.AppointmentCompleted += Passport.OnAppointmentCompleted;
        TreatmentPlans.PlanCompleted += Passport.OnPlanCompleted;

        // Задача 4 (Lab13): третій слухач на ті самі події. Жоден із
        // трьох не знає про існування двох інших.
        Patients.PatientAdded += Tracker.OnPatientAdded;
        Appointments.AppointmentBooked += Tracker.OnAppointmentBooked;
        Appointments.UrgentAppointmentBooked += Tracker.OnUrgentAppointmentBooked;
        Appointments.AppointmentCancelled += Tracker.OnAppointmentCancelled;
        Appointments.AppointmentCompleted += Tracker.OnAppointmentCompleted;
        Billing.PaymentReceived += Tracker.OnPaymentReceived;
        TreatmentPlans.PlanCompleted += Tracker.OnPlanCompleted;
    }

    // Розклад на конкретну дату
    public void DisplaySchedule(DateTime date)
    {
        Console.WriteLine($"=== Розклад на {date.ToString("dd.MM.yyyy")} ===");
        Appointments.DisplayList(Appointments.GetByDate(date));
    }

    // Загальний звіт клініки
    public void GenerateReport()
    {
        Appointment[] upcoming = Appointments.GetUpcoming();   // отримуємо один раз

        Console.WriteLine("==========================================");
        Console.WriteLine($"  ЗВІТ КЛІНІКИ: {Name}");
        Console.WriteLine("==========================================");
        Console.WriteLine($"Пацієнтів: {Patients.Count}");
        Console.WriteLine($"Лікарів: {Doctors.Count}");
        Console.WriteLine($"Майбутніх записів: {upcoming.Length}");
        Console.WriteLine("------------------------------------------");
        Console.WriteLine("Навантаження лікарів:");

        Doctor[] allDoctors = Doctors.GetAll();
        for (int i = 0; i < allDoctors.Length; i++)
        {
            int count = 0;
            for (int j = 0; j < upcoming.Length; j++)
            {
                if (upcoming[j].DoctorId == allDoctors[i].Id)
                {
                    count++;
                }
            }
            Console.WriteLine($"  {allDoctors[i].FullName} ({ClinicFormatter.FormatSpeciality(allDoctors[i].Speciality)}): {count} записів");
        }
        Console.WriteLine("==========================================");
    }
}
