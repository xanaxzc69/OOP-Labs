using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Задача 3 (Lab15). Складання умови відбору з окремих частин.
//
// Раніше умова «термінові і не оплачені» писалася однією злиплою
// лямбдою, і зібрати її з частин під час роботи програми було
// неможливо. Тут умови додаються по одній, а клас сам комбінує їх
// через «і», «або» та «не».
//
// Усе сховище класу — ОДНЕ поле: поточна комбінована умова. Кожне
// додавання не зберігає нову умову окремо, а загортає стару й нову
// в одну нову функцію.
public class AppointmentFilter
{
    // null означає «фільтр порожній» — тоді проходить усе.
    // Це зручніше за заглушку a => true: за null одразу видно, що
    // умов ще не додавали, і Apply може повернути колекцію без обходу.
    private Func<Appointment, bool> _predicate = null;

    // Чи є хоч одна умова — знадобиться меню, щоб не вводити в оману
    public bool IsEmpty => _predicate == null;

    // ---------- Додавання умов ----------

    // Повертає this, тому виклики ланцюжаться:
    //     filter.Add(a => a is UrgentAppointment).And(a => !a.IsPaid)
    public AppointmentFilter Add(Func<Appointment, bool> predicate)
    {
        if (predicate == null) return this;

        // Перша умова просто стає поточною — комбінувати ще нема з чим
        if (_predicate == null)
        {
            _predicate = predicate;
            return this;
        }

        // ГОЛОВНА ПАСТКА ЦІЄЇ ЗАДАЧІ.
        //
        // Лямбда захоплює не значення змінної, а саму змінну. Якби
        // всередині нової лямбди стояло звернення до поля _predicate,
        // вона захопила б ПОЛЕ. А вже наступним рядком у це поле
        // записується сама ця лямбда — і під час виклику вона
        // викликала б саму себе. Результат: StackOverflowException.
        //
        // Рятує локальна копія: current — окрема змінна, яка після
        // створення лямбди вже не змінюється. Лямбда захоплює саме її
        // і завжди бачить попередню умову, а не себе.
        Func<Appointment, bool> current = _predicate;
        _predicate = a => current(a) && predicate(a);

        return this;
    }

    // And — те саме, що Add. Існує лише заради читабельності ланцюга:
    // Add(...).And(...).And(...) читається природніше, ніж три Add.
    public AppointmentFilter And(Func<Appointment, bool> predicate)
    {
        return Add(predicate);
    }

    // Те саме, але через «або». Якщо умов ще не було, перша умова
    // просто стає поточною: «нічого або X» — це X.
    public AppointmentFilter Or(Func<Appointment, bool> predicate)
    {
        if (predicate == null) return this;

        if (_predicate == null)
        {
            _predicate = predicate;
            return this;
        }

        Func<Appointment, bool> current = _predicate;
        _predicate = a => current(a) || predicate(a);

        return this;
    }

    // Заперечення поточної комбінованої умови.
    //
    // Порожній фільтр логічно означає «проходить усе», тому його
    // заперечення означає «не проходить ніщо». Так заперечення
    // лишається послідовним: Negate() двічі повертає до початкового
    // сенсу в будь-якому випадку.
    public AppointmentFilter Negate()
    {
        if (_predicate == null)
        {
            _predicate = a => false;
            return this;
        }

        Func<Appointment, bool> current = _predicate;
        _predicate = a => !current(a);

        return this;
    }

    // ---------- Застосування ----------

    // Порожній фільтр не відсіює нічого — повертаємо джерело як є.
    public IEnumerable<Appointment> Apply(IEnumerable<Appointment> source)
    {
        if (source == null) return Enumerable.Empty<Appointment>();
        if (_predicate == null) return source;

        return source.Where(_predicate);
    }

    // Повертає фільтр у початковий стан. Потрібно тому, що об'єкт
    // живе довго: без очищення умови з попереднього запуску меню
    // накладалися б на нові.
    public void Reset()
    {
        _predicate = null;
    }
}
