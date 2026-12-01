using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Задача 4 (Lab10). Аналітичний модуль клініки.
//
// Джерела даних менеджер не створює, а отримує ззовні через конструктор:
// він лише читає вже наявні записи, лікарів і пацієнтів.
//
// Задача 1 (Lab14). Обидва методи статистики переписані з вкладених
// циклів на LINQ. Лінивість, заради якої в Лабі 10 використовувався
// yield return, нікуди не зникла: Select теж повертає послідовність,
// яка обчислюється поелементно під час перебору. Різниця лише в тому,
// що тепер у коді видно, ЩО рахується, а не як влаштований перебір.

public class AnalyticsManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;

    public AnalyticsManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients)
    {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
    }

    // ---------- Статистика лікарів ----------

    // Повертається не готовий масив, а послідовність, яку можна перебирати.
    // Тіло методу не виконується в момент виклику: воно запускається лише
    // тоді, коли починається foreach, і щоразу зупиняється на yield return.
    public IEnumerable<DoctorStats> ComputeDoctorStats()
    {
        // Задача 1 (Lab14). Той самий алгоритм, записаний декларативно.
        //
        // Раніше тут був вкладений цикл із трьома тимчасовими змінними
        // (лічильник, сума, максимум). Тепер кожна з них — окремий
        // оператор: Count(), Sum(), Max(). Код описує ЩО порахувати,
        // а не ЯК перебирати.
        //
        // Масив прийомів дістаємо ОДИН раз, до Select. Якби GetAll()
        // стояв усередині лямбди, він виконувався б заново для кожного
        // лікаря — на сотні лікарів це сотні повних проходів по базі.
        Appointment[] all = _appointments.GetAll();

        return _doctors.GetAll().Select(d =>
        {
            // Проміжна змінна потрібна тому, що відібрані прийоми
            // використовуються тричі. Без ToArray() послідовність
            // перебиралася б заново на кожен агрегат.
            //
            // Скасовані прийоми не відбулися — відсіюємо їх тут,
            // як і до рефакторингу.
            Appointment[] active = all
                .Where(a => a.DoctorId == d.Id && !a.IsCancelled)
                .ToArray();

            return new DoctorStats(
                d.Id,
                d.FullName,
                active.Count(),
                active.Sum(a => a.GetCost()),
                // Max() на порожній послідовності кидає виняток, тому
                // для лікаря без прийомів віддаємо DateTime.MinValue —
                // рівно те саме значення, що було в циклі
                active.Any() ? active.Max(a => a.ScheduledAt) : DateTime.MinValue);
        });
    }

    // ---------- Статистика пацієнтів ----------

    public IEnumerable<PatientStats> ComputePatientStats()
    {
        Appointment[] all = _appointments.GetAll();

        return _patients.GetAll().Select(p =>
        {
            Appointment[] active = all
                .Where(a => a.PatientId == p.Id && !a.IsCancelled)
                .ToArray();

            return new PatientStats(
                p.Id,
                p.FullName,
                active.Count(),
                active.Sum(a => a.GetCost()),
                active.Any() ? active.Max(a => a.ScheduledAt) : DateTime.MinValue);
        });
    }

    // ---------- Демонстрація лінивості ----------

    // Задача 1 (Lab14): цикл із break замінено на Take.
    //
    // Поведінка та сама: Take(n) теж припиняє перебір, щойно набрав
    // потрібну кількість, тому статистика решти лікарів не
    // обчислюється взагалі. Але намір тепер видно з першого погляду.
    public List<DoctorStats> TakeTopDoctors(int howMany)
    {
        if (howMany <= 0) return new List<DoctorStats>();

        return ComputeDoctorStats().Take(howMany).ToList();
    }
}
