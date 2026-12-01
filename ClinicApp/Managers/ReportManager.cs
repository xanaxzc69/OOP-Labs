using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Задача 3 (Lab14). Звіти іншої природи.
//
// Чому окремий клас, а не ще сім методів в AnalyticsManager:
// в аналітики чітка відповідальність — порахувати однакову статистику
// по кожному лікарю й кожному пацієнту, щоб потім її сортувати.
// Тутешні звіти влаштовані інакше: групування за спеціальністю,
// вибірка топ-N, виручка по місяцях, перевірка «чи є хоч один».
// Змішувати це в одному класі означало б зробити його відповідальним
// одразу за все.
//
// Жодного циклу for чи foreach у класі немає: кожен звіт — це один
// вираз запиту, який читається приблизно так само, як формулюється
// словами.
public class ReportManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;

    // Статистику по лікарях уже вміє рахувати аналітика. Дублювати ту
    // саму логіку заради GetTopEarners не можна — тримаємо посилання
    // й перевикористовуємо готовий результат.
    private readonly AnalyticsManager _analytics;

    public ReportManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients)
    {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
        _analytics = new AnalyticsManager(appointments, doctors, patients);
    }

    // ---------- 1. Статистика по спеціальностях ----------
    //
    // GroupBy розкладає лікарів у «стопки» за спеціальністю: кожна група
    // має ключ (саму спеціальність) і список своїх лікарів. Далі для
    // групи треба знайти її прийоми — для цього збираємо Id лікарів
    // групи в масив і відбираємо прийоми, чий DoctorId у ньому є.
    public IEnumerable<SpecialityReport> GetSpecialityStats()
    {
        // Прийоми дістаємо один раз, а не всередині кожної групи
        Appointment[] all = _appointments.GetAll();

        return _doctors.GetAll()
            .GroupBy(d => d.Speciality)
            .Select(g =>
            {
                int[] doctorIds = g.Select(d => d.Id).ToArray();

                Appointment[] active = all
                    .Where(a => doctorIds.Contains(a.DoctorId) && !a.IsCancelled)
                    .ToArray();

                return new SpecialityReport(
                    g.Key,
                    g.Count(),
                    active.Count(),
                    active.Sum(a => a.GetCost()));
            })
            .OrderByDescending(r => r.TotalRevenue);
    }

    // ---------- 2. Найзавантаженіший лікар ----------
    //
    // FirstOrDefault, а не First: якщо лікарів у системі немає взагалі,
    // First кинув би виняток, а FirstOrDefault спокійно поверне null.
    // Саме тому тип результату — рядок, який може бути порожнім.
    public string FindBusiestDoctorName()
    {
        Appointment[] all = _appointments.GetAll();

        return _doctors.GetAll()
            .OrderByDescending(d => all.Count(a => a.DoctorId == d.Id && !a.IsCancelled))
            .Select(d => d.FullName)
            .FirstOrDefault();
    }

    // ---------- 3. Пацієнти з кількома візитами ----------
    //
    // Join зшиває дві колекції за спільним ключем, як JOIN у SQL:
    // ключ групи прийомів — PatientId, ключ пацієнта — Id. Без нього
    // ми мали б лише номери пацієнтів, а потрібні імена.
    public IEnumerable<string> GetPatientsWithMultipleVisits(int minVisits)
    {
        return _appointments.GetAll()
            .Where(a => !a.IsCancelled)
            .GroupBy(a => a.PatientId)
            .Where(g => g.Count() >= minVisits)
            .Join(_patients.GetAll(),
                  g => g.Key,          // ключ з боку груп
                  p => p.Id,           // ключ з боку пацієнтів
                  (g, p) => p.FullName);
    }

    // ---------- 4. Топ-N лікарів за виручкою ----------
    //
    // Take ставиться ПІСЛЯ сортування. Якби він стояв перед
    // OrderByDescending, ми взяли б перших n лікарів у довільному
    // порядку й лише потім їх упорядкували — тобто випадкову вибірку.
    public IEnumerable<DoctorStats> GetTopEarners(int n)
    {
        if (n <= 0)
        {
            return Enumerable.Empty<DoctorStats>();
        }

        return _analytics.ComputeDoctorStats()
            .OrderByDescending(s => s.TotalRevenue)
            .Take(n);
    }

    // ---------- 5. Чи є термінові прийоми ----------
    //
    // Any зупиняється на першому ж збігу. Це ефективніше за
    // Count(умова) > 0, який спершу перерахує геть усі збіги,
    // хоча відповідь відома вже після першого.
    public bool HasAnyUrgentAppointments()
    {
        return _appointments.GetAll().Any(a => a is UrgentAppointment);
    }

    // ---------- 6. Активні спеціальності ----------
    //
    // Select дістає спеціальність кожного лікаря, Distinct прибирає
    // повтори, OrderBy упорядковує за порядком значень у перерахуванні.
    public IEnumerable<Speciality> GetActiveSpecialities()
    {
        return _doctors.GetAll()
            .Select(d => d.Speciality)
            .Distinct()
            .OrderBy(s => s);
    }

    // ---------- 7. Виручка по місяцях ----------
    //
    // Ключ групування — анонімний тип з двох полів: рік і місяць.
    // Групувати лише за місяцем не можна, бо жовтень 2025-го і жовтень
    // 2026-го злилися б в одну групу.
    //
    // Результат — кортеж з іменованими полями: для трьох чисел окремий
    // клас заводити надмірно, а імена Year, Month і Total роблять
    // звернення читабельним.
    public IEnumerable<(int Year, int Month, decimal Total)> GetMonthlyRevenue()
    {
        return _appointments.GetAll()
            .Where(a => !a.IsCancelled)
            .GroupBy(a => new { a.ScheduledAt.Year, a.ScheduledAt.Month })
            .Select(g => (Year: g.Key.Year,
                          Month: g.Key.Month,
                          Total: g.Sum(a => a.GetCost())))
            .OrderBy(r => r.Year)
            .ThenBy(r => r.Month);
    }
}
