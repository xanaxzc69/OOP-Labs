using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Extensions;

// Задача 1 (Lab15). Методи розширення для колекцій прийомів.
//
// Проблема, яку вони вирішують: умова «неоплачений і не скасований»
// була розкидана по п'яти місцях коду у вигляді однакової лямбди.
// Варто було уточнити правило — довелося б правити п'ять місць, і
// якесь одне неодмінно забулося б.
//
// Метод розширення — статичний метод статичного класу, у якого перший
// параметр позначено словом this. Після цього він викликається так,
// ніби завжди існував у типі: appointments.Unpaid(). Саме так
// влаштований увесь LINQ — Where і Select теж є методами розширення
// над IEnumerable<T>.
//
// Методи повертають IEnumerable<Appointment>, тому ланцюжаться між
// собою і з LINQ: GetAll().Upcoming().CostAbove(500).TotalCost()
public static class AppointmentExtensions
{
    // Неоплачені: гроші ще очікуються. Скасований прийом сюди не
    // входить — за те, що не відбулося, платити не треба.
    public static IEnumerable<Appointment> Unpaid(this IEnumerable<Appointment> source)
    {
        return source.Where(a => !a.IsPaid && !a.IsCancelled);
    }

    // Майбутні: модель уже вміє відповісти на це питання сама
    public static IEnumerable<Appointment> Upcoming(this IEnumerable<Appointment> source)
    {
        return source.Where(a => a.IsUpcoming);
    }

    public static IEnumerable<Appointment> ByDoctor(this IEnumerable<Appointment> source, int doctorId)
    {
        return source.Where(a => a.DoctorId == doctorId);
    }

    public static IEnumerable<Appointment> ByPatient(this IEnumerable<Appointment> source, int patientId)
    {
        return source.Where(a => a.PatientId == patientId);
    }

    // Прострочені — це НЕ просто «дата в минулому».
    //
    // Три умови разом: час прийому вже минув, прийом не скасовано
    // і за нього досі не заплачено. Якщо прибрати будь-яку з них,
    // у список потраплять або скасовані візити, за які ніхто нічого
    // не винен, або вже оплачені — тобто борг, якого не існує.
    public static IEnumerable<Appointment> Overdue(this IEnumerable<Appointment> source)
    {
        return source.Where(a => a.ScheduledAt < DateTime.Now && !a.IsCancelled && !a.IsPaid);
    }

    // minCost потрапляє всередину лямбди — це замикання: лямбда
    // запам'ятовує параметр і після того, як метод завершився
    public static IEnumerable<Appointment> CostAbove(this IEnumerable<Appointment> source, decimal minCost)
    {
        return source.Where(a => a.GetCost() > minCost);
    }

    // Термінальний метод: повертає число, а не продовження ланцюга.
    // Тому стоїть завжди останнім: ...Unpaid().TotalCost()
    public static decimal TotalCost(this IEnumerable<Appointment> source)
    {
        return source.Sum(a => a.GetCost());
    }
}
