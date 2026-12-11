using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace Lab5_Students
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private const string DefaultFileName = "students.json";

        private readonly Repository<Student> _repository = new Repository<Student>();
        private readonly HashSet<int> _usedIds = new HashSet<int>();
        private readonly JsonStorageService _storage = new JsonStorageService();

       
        private readonly Dictionary<string, StudentSortDelegate> _sortDelegates;

        private readonly Dictionary<string, Comparison<Student>> _comparisons;

        private string _groupName = "КН-21";
        private Student? _selectedStudent;

        private string _inputId = "";
        private string _inputName = "";
        private string _inputAge = "";
        private string _inputMass = "";
        private string _inputMarks = "";

        private string _searchText = "";
        private string _minAverageMarkText = "";
        private string _sortFieldInput = "name";
        private string _statusText = "Готово до роботи.";
        private string _linqSummaryText = "";

        public ObservableCollection<Student> Students { get; } = new ObservableCollection<Student>();
        public ICollectionView StudentsView { get; }

        public string GroupName
        {
            get => _groupName;
            set
            {
                _groupName = value;
                OnPropertyChanged();
            }
        }

        public Student? SelectedStudent
        {
            get => _selectedStudent;
            set
            {
                _selectedStudent = value;
                OnPropertyChanged();
                FillFormFromSelected();
            }
        }

        public string InputId
        {
            get => _inputId;
            set { _inputId = value; OnPropertyChanged(); }
        }

        public string InputName
        {
            get => _inputName;
            set { _inputName = value; OnPropertyChanged(); }
        }

        public string InputAge
        {
            get => _inputAge;
            set { _inputAge = value; OnPropertyChanged(); }
        }

        public string InputMass
        {
            get => _inputMass;
            set { _inputMass = value; OnPropertyChanged(); }
        }

        public string InputMarks
        {
            get => _inputMarks;
            set { _inputMarks = value; OnPropertyChanged(); }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                StudentsView.Refresh();
                UpdateLinqStatistics();
            }
        }

        public string MinAverageMarkText
        {
            get => _minAverageMarkText;
            set
            {
                _minAverageMarkText = value;
                OnPropertyChanged();
                StudentsView.Refresh();
                UpdateLinqStatistics();
            }
        }

        public string SortFieldInput
        {
            get => _sortFieldInput;
            set
            {
                _sortFieldInput = value;
                OnPropertyChanged();
            }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(); }
        }

        public string LinqSummaryText
        {
            get => _linqSummaryText;
            set { _linqSummaryText = value; OnPropertyChanged(); }
        }

        public ICommand AddCommand { get; }
        public ICommand UpdateCommand { get; }
        public ICommand RemoveCommand { get; }
        public ICommand ClearFormCommand { get; }
        public ICommand SortCommand { get; }
        public ICommand ResetFiltersCommand { get; }
        public ICommand SaveJsonCommand { get; }
        public ICommand LoadJsonCommand { get; }

        public MainViewModel()
        {
            _sortDelegates = new Dictionary<string, StudentSortDelegate>(StringComparer.OrdinalIgnoreCase)
            {
                ["name"] = CompareByNameDelegate,
                ["age"] = delegate (Student a, Student b) { return a.Age.CompareTo(b.Age); },
                ["mass"] = (a, b) => a.Mass.CompareTo(b.Mass),
                ["mark"] = (a, b) => b.AverageMark.CompareTo(a.AverageMark) // за спаданням середнього балу
            };

            _comparisons = new Dictionary<string, Comparison<Student>>(StringComparer.OrdinalIgnoreCase)
            {
                ["name"] = (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase),
                ["age"] = (a, b) => a.Age.CompareTo(b.Age),
                ["mass"] = (a, b) => a.Mass.CompareTo(b.Mass),
                ["mark"] = (a, b) => b.AverageMark.CompareTo(a.AverageMark)
            };

            StudentsView = CollectionViewSource.GetDefaultView(Students);
            StudentsView.Filter = FilterStudentsPredicate;

            AddCommand = new RelayCommand(_ => AddStudent());
            UpdateCommand = new RelayCommand(_ => UpdateStudent(), _ => SelectedStudent != null);
            RemoveCommand = new RelayCommand(_ => RemoveStudent(), _ => SelectedStudent != null);
            ClearFormCommand = new RelayCommand(_ => ClearForm());
            SortCommand = new RelayCommand(param => SortStudents(param?.ToString() ?? SortFieldInput));
            ResetFiltersCommand = new RelayCommand(_ => ResetFilters());
            SaveJsonCommand = new RelayCommand(_ => SaveToJson());
            LoadJsonCommand = new RelayCommand(_ => LoadFromJson());

            SeedInitialData();
        }

        private static int CompareByNameDelegate(Student first, Student second)
        {
            return string.Compare(first.Name, second.Name, StringComparison.CurrentCultureIgnoreCase);
        }

        private void SeedInitialData()
        {
            var initial = new List<Student>
            {
                new Student(1, "Коваленко Іван", 19, 72.5, new List<int> { 85, 90, 88 }),
                new Student(2, "Бондаренко Олена", 18, 56.0, new List<int> { 95, 92, 96 }),
                new Student(3, "Мельник Тарас", 20, 81.2, new List<int> { 74, 78, 80 }),
                new Student(4, "Шевченко Марія", 19, 60.4, new List<int> { 88, 84, 91 }),
                new Student(5, "Ткаченко Андрій", 21, 76.0, new List<int> { 65, 70, 68 })
            };

            SyncCollection(initial);
            StatusText = "Завантажено початковий список студентів.";
        }

        private void SyncCollection(IEnumerable<Student> items)
        {
            _repository.Clear();
            _usedIds.Clear();
            Students.Clear();

            foreach (var s in items)
            {
                if (_usedIds.Add(s.Id))
                {
                    _repository.Add(s);
                    Students.Add(s);
                }
            }

            StudentsView.Refresh();
            UpdateLinqStatistics();
        }

        private bool FilterStudentsPredicate(object obj)
        {
            if (obj is not Student student)
                return false;

            StudentFilterDelegate nameFilter = s =>
                string.IsNullOrWhiteSpace(SearchText) ||
                s.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase);

            if (!nameFilter(student))
                return false;

            if (!string.IsNullOrWhiteSpace(MinAverageMarkText))
            {
                string normalized = MinAverageMarkText.Trim().Replace(',', '.');
                if (double.TryParse(normalized, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double minMark))
                {
                    if (student.AverageMark < minMark)
                        return false;
                }
            }

            return true;
        }

        private void AddStudent()
        {
            if (!TryParseStudentForm(out Student? newStudent, out string error))
            {
                MessageBox.Show(error, "Помилка введення", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_usedIds.Contains(newStudent!.Id))
            {
                MessageBox.Show($"Студент з ID = {newStudent.Id} вже існує.", "Дублікат ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _usedIds.Add(newStudent.Id);
            _repository.Add(newStudent);
            Students.Add(newStudent);

            StudentsView.Refresh();
            UpdateLinqStatistics();
            ClearForm();
            StatusText = $"Додано студента: {newStudent.Name} (ID: {newStudent.Id}).";
        }

        private void UpdateStudent()
        {
            if (SelectedStudent == null)
                return;

            if (!TryParseStudentForm(out Student? edited, out string error))
            {
                MessageBox.Show(error, "Помилка введення", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int oldId = SelectedStudent.Id;
            if (edited!.Id != oldId && _usedIds.Contains(edited.Id))
            {
                MessageBox.Show($"Студент з ID = {edited.Id} вже існує.", "Дублікат ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool updatedInRepo = _repository.Update(s => s.Id == oldId, edited);
            if (updatedInRepo)
            {
                _usedIds.Remove(oldId);
                _usedIds.Add(edited.Id);

                int index = Students.IndexOf(SelectedStudent);
                if (index >= 0)
                {
                    Students[index] = edited;
                    SelectedStudent = edited;
                }

                StudentsView.Refresh();
                UpdateLinqStatistics();
                StatusText = $"Оновлено дані студента: {edited.Name}.";
            }
        }

        private void RemoveStudent()
        {
            if (SelectedStudent == null)
                return;

            Student toRemove = SelectedStudent;
            if (_repository.Remove(toRemove))
            {
                _usedIds.Remove(toRemove.Id);
                Students.Remove(toRemove);
                ClearForm();
                StudentsView.Refresh();
                UpdateLinqStatistics();
                StatusText = $"Вилучено студента: {toRemove.Name}.";
            }
        }

        private void SortStudents(string rawKey)
        {
            string key = (rawKey ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(key))
                key = "name";

            if (!_sortDelegates.TryGetValue(key, out StudentSortDelegate? selectedDelegate))
            {
                MessageBox.Show(
                    $"Невідоме поле сортування: '{key}'. Доступні варіанти: name, age, mass, mark.",
                    "Помилка сортування",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }


            if (Students.Count <= 1)
            {
                StatusText = $"Сортування ({key}) виконано (елементів: {Students.Count}).";
                return;
            }

            List<Student> sortedList = Students.ToList();
            sortedList.Sort((a, b) => selectedDelegate(a, b));

            Comparison<Student> comparison = _comparisons[key];
            sortedList.Sort(comparison);

            Students.Clear();
            foreach (var student in sortedList)
            {
                Students.Add(student);
            }

            StudentsView.Refresh();
            StatusText = $"Відсортовано за полем '{key.ToLowerInvariant()}'.";
        }

        private void ResetFilters()
        {
            SearchText = "";
            MinAverageMarkText = "";
            StatusText = "Фільтри та пошук скинуто.";
        }

        private void SaveToJson()
        {
            try
            {
                var group = new StudentGroup(GroupName)
                {
                    Students = _repository.GetAll()
                };
                _storage.Save(DefaultFileName, group);
                StatusText = $"Збережено {group.Students.Count} записів у файл {DefaultFileName}.";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    $"Не вдалося зберегти файл '{DefaultFileName}'.{Environment.NewLine}Причина: {ex.Message}",
                    "Помилка збереження JSON",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadFromJson()
        {
            try
            {
                StudentGroup loadedGroup = _storage.Load(DefaultFileName);
                GroupName = string.IsNullOrWhiteSpace(loadedGroup.GroupName) ? "КН-21" : loadedGroup.GroupName;
                SyncCollection(loadedGroup.Students);
                ClearForm();
                StatusText = $"Завантажено {Students.Count} записів із файлу {DefaultFileName}.";
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException || ex is JsonException || ex is IOException)
            {
                MessageBox.Show(
                    $"Помилка під час читання JSON-файлу '{DefaultFileName}'.{Environment.NewLine}Причина: {ex.Message}",
                    "Помилка завантаження JSON",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                StatusText = $"Помилка читання {DefaultFileName}: {ex.Message}";
            }
        }

        private void UpdateLinqStatistics()
        {
            var visibleStudents = StudentsView.Cast<Student>().ToList();
            if (visibleStudents.Count == 0)
            {
                LinqSummaryText = "Відображено записів: 0 (збігів не знайдено).";
                return;
            }

            // Ланцюжок LINQ: Where, OrderBy, Select, GroupBy
            double overallAvg = visibleStudents
                .Select(s => s.AverageMark)
                .Average();

            int highAchieversCount = visibleStudents
                .Where(s => s.AverageMark >= 85.0)
                .Count();

            var ageGroups = visibleStudents
                .OrderBy(s => s.Age)
                .GroupBy(s => s.Age)
                .Select(g => $"{g.Key} р. ({g.Count()})");

            string ageDistribution = string.Join(", ", ageGroups);

            LinqSummaryText = $"Відображено: {visibleStudents.Count} з {Students.Count} | " +
                              $"Середній бал вибірки: {overallAvg:F2} | " +
                              $"Відмінників (>=85): {highAchieversCount} | " +
                              $"За віком: {ageDistribution}";
        }

        private void FillFormFromSelected()
        {
            if (SelectedStudent == null)
                return;

            InputId = SelectedStudent.Id.ToString();
            InputName = SelectedStudent.Name;
            InputAge = SelectedStudent.Age.ToString();
            InputMass = SelectedStudent.Mass.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
            InputMarks = string.Join(", ", SelectedStudent.Marks);
        }

        private void ClearForm()
        {
            SelectedStudent = null;
            InputId = "";
            InputName = "";
            InputAge = "";
            InputMass = "";
            InputMarks = "";
        }

        private bool TryParseStudentForm(out Student? student, out string error)
        {
            student = null;
            error = "";

            if (!int.TryParse(InputId.Trim(), out int id) || id <= 0)
            {
                error = "ID має бути додатним цілим числом.";
                return false;
            }

            string name = InputName.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Введіть прізвище та ім'я студента.";
                return false;
            }

            if (!int.TryParse(InputAge.Trim(), out int age) || age < 15 || age > 100)
            {
                error = "Вік має бути цілим числом від 15 до 100.";
                return false;
            }

            string normalizedMass = InputMass.Trim().Replace(',', '.');
            if (!double.TryParse(normalizedMass, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double mass) || mass <= 0 || mass > 300)
            {
                error = "Маса має бути додатним числом (наприклад, 68.5).";
                return false;
            }

            var marks = new List<int>();
            if (!string.IsNullOrWhiteSpace(InputMarks))
            {
                string[] parts = InputMarks.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string part in parts)
                {
                    if (!int.TryParse(part.Trim(), out int mark) || mark < 0 || mark > 100)
                    {
                        error = $"Некоректна оцінка '{part}'. Оцінки мають бути цілими числами від 0 до 100.";
                        return false;
                    }
                    marks.Add(mark);
                }
            }

            student = new Student(id, name, age, mass, marks);
            return true;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}