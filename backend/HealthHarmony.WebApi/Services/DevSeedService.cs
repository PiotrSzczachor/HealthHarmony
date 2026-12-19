using System.Text;
using HealthHarmony.Common.Constants;
using HealthHarmony.Models.Addresses.Entities;
using HealthHarmony.Models.Auth.Entities;
using HealthHarmony.Models.Clinics.Entities;
using HealthHarmony.Models.Doctors.Entities;
using HealthHarmony.Models.Documents.Entities;
using HealthHarmony.Models.Patients.Entities;
using HealthHarmony.Models.Visits.Dto;
using HealthHarmony.Models.Visits.Entities;
using HealthHarmony.Models.Visits.Enums;
using HealthHarmony.SQL;
using HealthHarmony.Visits.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HealthHarmony.WebApi.Services
{
    public class DevSeedService
    {
        public const string DefaultPassword = "Password123!";

        private readonly HealthHarmonyContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IVisitsService _visitsService;
        private readonly ILogger<DevSeedService> _logger;

        public DevSeedService(
            HealthHarmonyContext context,
            UserManager<User> userManager,
            IVisitsService visitsService,
            ILogger<DevSeedService> logger)
        {
            _context = context;
            _userManager = userManager;
            _visitsService = visitsService;
            _logger = logger;
        }

        public async Task SeedDemoDataAsync()
        {
            // Ensure accounts exist even if partially seeded before
            var adminUser = await EnsureUserAsync(
                "admin@healthharmony.local",
                "Adam",
                "Nowak",
                Roles.Admin);

            var doctor1User = await EnsureUserAsync(
                "doctor@healthharmony.local",
                "Anna",
                "Kowalska",
                Roles.Doctor);

            var doctor2User = await EnsureUserAsync(
                "doctor2@healthharmony.local",
                "Marek",
                "Zieliński",
                Roles.Doctor);

            var patient1User = await EnsureUserAsync(
                "patient@healthharmony.local",
                "Jan",
                "Kowalski",
                Roles.Patient);

            var patient2User = await EnsureUserAsync(
                "patient2@healthharmony.local",
                "Maria",
                "Wiśniewska",
                Roles.Patient);

            // Seed specializations
            var specializations = await EnsureSpecializationsAsync(
                "Kardiologia",
                "Interna",
                "Dermatologia",
                "Pediatria",
                "Ortopedia");

            // Seed clinics
            var warsawClinic = await EnsureClinicAsync(
                "HealthHarmony Centrum Warszawa",
                "warszawa@healthharmony.local",
                "+48 22 123 45 67",
                new Address
                {
                    Street = "Marszałkowska",
                    BuildingNumber = "100",
                    PostalCode = "00-026",
                    City = "Warszawa",
                    Country = "Poland",
                    Latitude = 52.2297,
                    Longitude = 21.0122
                });

            var krakowClinic = await EnsureClinicAsync(
                "HealthHarmony Klinika Kraków",
                "krakow@healthharmony.local",
                "+48 12 765 43 21",
                new Address
                {
                    Street = "Floriańska",
                    BuildingNumber = "25",
                    PostalCode = "31-019",
                    City = "Kraków",
                    Country = "Poland",
                    Latitude = 50.0647,
                    Longitude = 19.9450
                });

            // Seed doctors
            var doctor1 = await EnsureDoctorAsync(
                doctor1User,
                acceptsRemotely: true,
                new[] { warsawClinic, krakowClinic },
                new[] { specializations["Kardiologia"], specializations["Interna"] });

            var doctor2 = await EnsureDoctorAsync(
                doctor2User,
                acceptsRemotely: false,
                new[] { warsawClinic },
                new[] { specializations["Dermatologia"], specializations["Pediatria"] });

            // Seed patients
            var patient1 = await EnsurePatientAsync(
                patient1User,
                "90010112345",
                new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                "+48 600 100 200");

            await EnsurePatientAsync(
                patient2User,
                "92051554321",
                new DateTime(1992, 5, 15, 0, 0, 0, DateTimeKind.Utc),
                "+48 600 300 400");

            // Seed doctor schedules and available visit slots
            await EnsureScheduleAsync(doctor1, doctor1User.Id, warsawClinic.Id, includeRemoteDays: true);
            await EnsureScheduleAsync(doctor2, doctor2User.Id, warsawClinic.Id, includeRemoteDays: false);

            // Seed sample booked visits and a completed visit with PDF document for patient1
            await EnsureSampleVisitsAndDocumentAsync(doctor1, patient1);

            _logger.LogInformation(
                "Dev demo seed complete. Accounts ready: {Admin}, {Doctor1}, {Doctor2}, {Patient1}, {Patient2}",
                adminUser.Email, doctor1User.Email, doctor2User.Email, patient1User.Email, patient2User.Email);
        }

        private async Task<User> EnsureUserAsync(string email, string firstName, string lastName, string role)
        {
            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                user = new User
                {
                    Email = email,
                    UserName = email,
                    FirstName = firstName,
                    LastName = lastName,
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user, DefaultPassword);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to seed user '{email}': {errors}");
                }
            }

            if (!await _userManager.IsInRoleAsync(user, role))
            {
                await _userManager.AddToRoleAsync(user, role);
            }

            return user;
        }

        private async Task<Dictionary<string, Specialization>> EnsureSpecializationsAsync(params string[] names)
        {
            var existing = await _context.Specializations
                .Where(s => names.Contains(s.Name))
                .ToDictionaryAsync(s => s.Name);

            var added = false;
            foreach (var name in names)
            {
                if (!existing.ContainsKey(name))
                {
                    var spec = new Specialization { Name = name };
                    _context.Specializations.Add(spec);
                    existing[name] = spec;
                    added = true;
                }
            }

            if (added)
            {
                await _context.SaveChangesAsync();
            }

            return existing;
        }

        private async Task<Clinic> EnsureClinicAsync(string name, string email, string phoneNumber, Address address)
        {
            var clinic = await _context.Clinics
                .Include(c => c.Address)
                .FirstOrDefaultAsync(c => c.Name == name);

            if (clinic != null)
            {
                return clinic;
            }

            clinic = new Clinic
            {
                Name = name,
                Email = email,
                PhoneNumber = phoneNumber,
                Address = address
            };

            _context.Clinics.Add(clinic);
            await _context.SaveChangesAsync();
            return clinic;
        }

        private async Task<Doctor> EnsureDoctorAsync(
            User user,
            bool acceptsRemotely,
            IEnumerable<Clinic> clinics,
            IEnumerable<Specialization> specializations)
        {
            var doctor = await _context.Doctors
                .Include(d => d.Clinics)
                .Include(d => d.Specializations)
                .FirstOrDefaultAsync(d => d.UserId == user.Id);

            if (doctor != null)
            {
                return doctor;
            }

            doctor = new Doctor
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                AcceptsRemotely = acceptsRemotely,
                UserId = user.Id,
                Clinics = clinics.ToList(),
                Specializations = specializations.ToList()
            };

            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();
            return doctor;
        }

        private async Task<Patient> EnsurePatientAsync(User user, string pesel, DateTime birthDate, string phoneNumber)
        {
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (patient != null)
            {
                return patient;
            }

            patient = new Patient
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                UserId = user.Id,
                Pesel = pesel,
                BirthDate = birthDate,
                PhoneNumber = phoneNumber
            };

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync();
            return patient;
        }

        private async Task EnsureScheduleAsync(Doctor doctor, string userId, Guid clinicId, bool includeRemoteDays)
        {
            var hasSchedule = await _context.DailySchedules.AnyAsync(s => s.DoctorId == doctor.Id);
            if (hasSchedule)
            {
                return;
            }

            var start = includeRemoteDays ? new TimeOnly(9, 0) : new TimeOnly(10, 0);
            var end = includeRemoteDays ? new TimeOnly(13, 0) : new TimeOnly(14, 0);
            var duration = TimeSpan.FromMinutes(30);

            WeekdayWorkingHours WorkDay(WeekdaysEnum weekday, bool remote) => new()
            {
                Weekday = weekday,
                StartHour = start,
                EndHour = end,
                Duration = duration,
                Remote = remote,
                DayOff = false,
                ClinicId = remote ? Guid.Empty : clinicId
            };

            WeekdayWorkingHours DayOff(WeekdaysEnum weekday) => new()
            {
                Weekday = weekday,
                StartHour = new TimeOnly(0, 0),
                EndHour = new TimeOnly(0, 0),
                Duration = TimeSpan.Zero,
                Remote = false,
                DayOff = true,
                ClinicId = Guid.Empty
            };

            var schedule = new WeeklyWorkSchedule
            {
                Monday = WorkDay(WeekdaysEnum.Monday, false),
                Tuesday = WorkDay(WeekdaysEnum.Tuesday, includeRemoteDays),
                Wednesday = WorkDay(WeekdaysEnum.Wednesday, false),
                Thursday = WorkDay(WeekdaysEnum.Thursday, includeRemoteDays),
                Friday = WorkDay(WeekdaysEnum.Friday, false),
                Saturday = DayOff(WeekdaysEnum.Saturday),
                Sunday = DayOff(WeekdaysEnum.Sunday)
            };

            await _visitsService.AddDoctorSchedule(schedule, userId);
        }

        private async Task EnsureSampleVisitsAndDocumentAsync(Doctor doctor, Patient patient)
        {
            var hasTakenVisits = await _context.Visits
                .AnyAsync(v => v.PatientId == patient.Id && v.VisitStatus == VisitStatusEnum.Taken);

            if (!hasTakenVisits)
            {
                var upcomingInClinic = await _context.Visits
                    .Where(v => v.DoctorId == doctor.Id
                                && v.VisitStatus == VisitStatusEnum.Avaliable
                                && !v.IsRemote
                                && v.VisitDate >= DateTime.Today.AddDays(1))
                    .OrderBy(v => v.VisitDate)
                    .ThenBy(v => v.StartHour)
                    .FirstOrDefaultAsync();

                if (upcomingInClinic != null)
                {
                    upcomingInClinic.PatientId = patient.Id;
                    upcomingInClinic.VisitStatus = VisitStatusEnum.Taken;
                    upcomingInClinic.Symptoms = "Kontrola ciśnienia tętniczego i okresowe badania.";
                }

                var upcomingRemote = await _context.Visits
                    .Where(v => v.DoctorId == doctor.Id
                                && v.VisitStatus == VisitStatusEnum.Avaliable
                                && v.IsRemote
                                && v.VisitDate >= DateTime.Today.AddDays(1))
                    .OrderBy(v => v.VisitDate)
                    .ThenBy(v => v.StartHour)
                    .FirstOrDefaultAsync();

                if (upcomingRemote != null)
                {
                    upcomingRemote.PatientId = patient.Id;
                    upcomingRemote.VisitStatus = VisitStatusEnum.Taken;
                    upcomingRemote.Symptoms = "Konsultacja wyników badań krwi (teleporada).";
                }

                await _context.SaveChangesAsync();
            }

            var hasDocuments = await _context.Documents.AnyAsync(d => d.PatientId == patient.Id);
            if (!hasDocuments)
            {
                var document = new Document
                {
                    Name = "Podsumowanie wizyty - Kardiologia",
                    Extension = "pdf",
                    Content = BuildSamplePdfBytes(),
                    PatientId = patient.Id,
                    DoctorId = doctor.Id
                };

                _context.Documents.Add(document);
                await _context.SaveChangesAsync();
            }
        }

        private static byte[] BuildSamplePdfBytes()
        {
            const string contentStream =
                "BT /F1 18 Tf 50 750 Td (HealthHarmony - Podsumowanie wizyty) Tj " +
                "/F1 12 Tf 0 -30 Td (Pacjent: Jan Kowalski) Tj " +
                "0 -20 Td (Lekarz: dr Anna Kowalska - Kardiologia) Tj " +
                "0 -20 Td (Zalecenia: Kontynuacja dotychczasowego leczenia, kontrola za 3 miesiace.) Tj ET";

            var sb = new StringBuilder();
            var offsets = new List<int>();

            sb.Append("%PDF-1.4\n");

            void AddObject(int id, string body)
            {
                offsets.Add(Encoding.ASCII.GetByteCount(sb.ToString()));
                sb.Append($"{id} 0 obj\n{body}\nendobj\n");
            }

            AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");
            AddObject(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
            AddObject(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>");
            AddObject(4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
            AddObject(5, $"<< /Length {Encoding.ASCII.GetByteCount(contentStream)} >>\nstream\n{contentStream}\nendstream");

            var xrefOffset = Encoding.ASCII.GetByteCount(sb.ToString());
            sb.Append($"xref\n0 {offsets.Count + 1}\n");
            sb.Append("0000000000 65535 f \n");
            foreach (var offset in offsets)
            {
                sb.Append($"{offset:D10} 00000 n \n");
            }

            sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }
    }
}
