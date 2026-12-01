using System;
using System.Collections.Generic;
using ClinicApp.Models;

namespace ClinicApp.Managers;

// Задача 4 (Lab15). Набір дій над записами.
//
// Якщо дія одна, достатньо foreach із тілом усередині. Але коли дій
// кілька і визначаються вони під час роботи програми — вивести на
// екран, записати в журнал, позначити оплаченим, — їх треба десь
// накопичити. Саме це й робить клас: зберігає список дій і виконує
// їх усі над кожним записом.
//
// Action<Appointment> — тип для «методу, що приймає прийом і нічого
// не повертає». Це пара до Func: Func відповідає на питання, Action
// виконує роботу.
public class AppointmentProcessor
{
    private readonly List<Action<Appointment>> _actions = new List<Action<Appointment>>();

    // Скільки дій накопичено — зручно показати користувачеві
    public int Count => _actions.Count;

    // ---------- Накопичення дій ----------

    public AppointmentProcessor Run(Action<Appointment> action)
    {
        if (action != null)
        {
            _actions.Add(action);
        }
        return this;
    }

    // Умовна дія — це теж ОДНА дія, просто побудована з двох частин.
    //
    // Важливо: тут нічого не виконується. Метод лише створює нову
    // лямбду, яка всередині себе перевірить умову, і кладе її в
    // список. Сама перевірка відбудеться пізніше, під час Execute,
    // і то для кожного запису окремо.
    public AppointmentProcessor RunIf(Func<Appointment, bool> predicate, Action<Appointment> action)
    {
        if (predicate == null || action == null) return this;

        _actions.Add(a =>
        {
            if (predicate(a))
            {
                action(a);
            }
        });

        return this;
    }

    // Поєднання двох дій — за тією самою логікою одна дія, яка
    // всередині викликає спершу першу, потім другу
    public AppointmentProcessor Combine(Action<Appointment> first, Action<Appointment> second)
    {
        if (first == null && second == null) return this;

        _actions.Add(a =>
        {
            if (first != null) first(a);
            if (second != null) second(a);
        });

        return this;
    }

    // ---------- Виконання ----------

    // Два вкладені цикли: зовнішній по записах, внутрішній по діях.
    // Порядок саме такий, щоб над одним записом усі дії відпрацювали
    // підряд — інакше вивід у консоль перемішався б.
    public void Execute(IEnumerable<Appointment> source)
    {
        if (source == null) return;

        foreach (Appointment appointment in source)
        {
            for (int i = 0; i < _actions.Count; i++)
            {
                _actions[i](appointment);
            }
        }
    }

    // Список сам не очищається, тому повторний Execute виконає ті самі
    // дії ще раз. Якщо це не потрібно — спершу Clear.
    public void Clear()
    {
        _actions.Clear();
    }
}
