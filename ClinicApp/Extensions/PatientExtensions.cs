using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Extensions;

// Задача 2 (Lab15). Методи розширення для колекцій пацієнтів.
public static class PatientExtensions
{
    // Повноліття модель уже вміє рахувати сама — тут лише фільтр
    public static IEnumerable<Patient> Adults(this IEnumerable<Patient> source)
    {
        return source.Where(p => p.IsAdult);
    }

    public static IEnumerable<Patient> ByBloodType(this IEnumerable<Patient> source, BloodType bloodType)
    {
        return source.Where(p => p.BloodType == bloodType);
    }

    // Колекція прийомів приходить ПАРАМЕТРОМ, а не береться з клініки.
    //
    // Метод розширення не повинен знати, звідки взялися дані: тоді його
    // можна застосувати і до повного списку прийомів, і до прийомів за
    // один день, і до тестового набору в перевірці. Якби всередині
    // стояло звернення до клініки, метод був би намертво прив'язаний
    // до однієї конкретної клініки.
    //
    // Any зупиняється на першому ж знайденому записі — рахувати всі
    // записи пацієнта, щоб відповісти «чи є хоч один», не потрібно.
    public static IEnumerable<Patient> WithAppointments(this IEnumerable<Patient> source,
                                                        IEnumerable<Appointment> appointments)
    {
        // Матеріалізуємо один раз: інакше послідовність перебиралася б
        // заново для кожного пацієнта
        Appointment[] all = appointments.ToArray();

        return source.Where(p => all.Any(a => a.PatientId == p.Id));
    }
}
