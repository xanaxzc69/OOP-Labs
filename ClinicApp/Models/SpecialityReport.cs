using System;
using ClinicApp.Enums;
using ClinicApp.Utils;

namespace ClinicApp.Models;

// Задача 2 (Lab14). Звіт по одній спеціальності.
//
// Метод GetSpecialityStats повертає для кожної спеціальності одразу
// кілька чисел. Можна було б віддати кортеж, але іменований клас має
// дві переваги: у нього є власний ToString(), і кожне число має назву,
// тож переплутати кількість лікарів із кількістю прийомів неможливо.
//
// Усі властивості лише для читання: звіт — це зафіксований результат
// обчислення, змінювати його після створення немає сенсу.
public class SpecialityReport
{
    public Speciality Speciality { get; }
    public int DoctorCount { get; }
    public int AppointmentCount { get; }
    public decimal TotalRevenue { get; }

    public SpecialityReport(Speciality speciality, int doctorCount,
                            int appointmentCount, decimal totalRevenue)
    {
        Speciality = speciality;
        DoctorCount = doctorCount;
        AppointmentCount = appointmentCount;
        TotalRevenue = totalRevenue;
    }

    // Українську назву спеціальності дає форматувальник із Лаби 04,
    // тому переклад не дублюється тут удруге
    public override string ToString()
    {
        return $"{ClinicFormatter.FormatSpeciality(Speciality)} | " +
               $"Лікарів: {DoctorCount} | Прийомів: {AppointmentCount} | " +
               $"Виручка: {TotalRevenue.ToString("F2")} грн";
    }
}
