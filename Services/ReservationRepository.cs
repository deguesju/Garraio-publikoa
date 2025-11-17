using Ariketa1.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Ariketa1.Services
{
    public interface IReservationRepository
    {
        List<Reservation> GetReservations();
        List<Reservation> GetActiveReservations();
        List<Seat> GetSeats();
        void AddReservation(Reservation reservation);
        void UpdateSeatStatus(int seatId, SeatStatus status);
        void DeleteReservation(int reservationId);
        void CancelReservation(int reservationId);
        void DeleteAllReservations();
        void SaveData();
        void LoadData();

        bool IsSeatAvailable(int seatId, DateTime date);
    }

    public class ReservationRepository : IReservationRepository
    {
        private List<Reservation> _bookings;
        private List<Seat> _seatingArrangement;
        private readonly string _jsonPath = "reservations.json";

        public ReservationRepository()
        {
            _bookings = new List<Reservation>();
            _seatingArrangement = new List<Seat>();
            GenerateSeats();
            LoadData();
        }

        private void GenerateSeats()
        {
            for (int row = 1; row <= 10; row++)
            {
                for (int col = 1; col <= 4; col++)
                {
                    _seatingArrangement.Add(new Seat
                    {
                        Id = (row * 10) + col,
                        SeatNumber = $"{row}-{col}",
                        Row = row,
                        Column = col,
                        Status = SeatStatus.Libre,
                        TransportType = TransportType.Autobusa,
                        Zone = col <= 2 ? ZoneType.Leihoa : ZoneType.Kalkutoa,
                        Price = 25.0,
                        Class = "Normala"
                    });
                }
            }

            for (int row = 1; row <= 8; row++)
            {
                for (int col = 1; col <= 6; col++)
                {
                    _seatingArrangement.Add(new Seat
                    {
                        Id = 100 + (row * 10) + col,
                        SeatNumber = $"{row}-{col}",
                        Row = row,
                        Column = col,
                        Status = SeatStatus.Libre,
                        TransportType = TransportType.Trena,
                        Zone = col <= 2 ? ZoneType.Leihoa : (col <= 4 ? ZoneType.Normala : ZoneType.Kalkutoa),
                        Price = 45.0,
                        Class = row <= 2 ? "Negozio" : "Ekonomikoa"
                    });
                }
            }

            for (int row = 1; row <= 12; row++)
            {
                for (int col = 1; col <= 8; col++)
                {
                    var zoneType = row <= 3 ? ZoneType.Lehen :
                                   (row <= 6 ? ZoneType.Negozio : ZoneType.Normala);

                    _seatingArrangement.Add(new Seat
                    {
                        Id = 200 + (row * 10) + col,
                        SeatNumber = $"{row}{(char)('A' + col - 1)}",
                        Row = row,
                        Column = col,
                        Status = SeatStatus.Libre,
                        TransportType = TransportType.Hegazkina,
                        Zone = zoneType,
                        Price = zoneType == ZoneType.Lehen ? 300.0 :
                               (zoneType == ZoneType.Negozio ? 150.0 : 75.0),
                        Class = zoneType.ToString()
                    });
                }
            }
        }

        public List<Reservation> GetReservations() => _bookings;

        public List<Reservation> GetActiveReservations()
        {
            return _bookings
                .Where(b => !b.IsCancelled && b.TravelDate >= DateTime.Today)
                .OrderBy(b => b.TravelDate)
                .ThenBy(b => b.SeatId)
                .ToList();
        }

        public List<Seat> GetSeats() => _seatingArrangement;

        public bool IsSeatAvailable(int seatId, DateTime date)
        {
            var existingBooking = _bookings.FirstOrDefault(b =>
                b.SeatId == seatId &&
                !b.IsCancelled &&
                b.TravelDate.Date == date.Date); 
            return existingBooking == null; 
        }

        public void AddReservation(Reservation reservation)
        {
            reservation.Id = _bookings.Count + 1;
            reservation.IsCancelled = false;
            _bookings.Add(reservation);
            SaveData();
        }

        public void UpdateSeatStatus(int seatId, SeatStatus status)
        {
            var targetSeat = _seatingArrangement.FirstOrDefault(s => s.Id == seatId);
            if (targetSeat != null)
            {
                targetSeat.Status = status;
                SaveData();
            }
        }

        public void DeleteReservation(int reservationId)
        {
            var targetReservation = _bookings.FirstOrDefault(r => r.Id == reservationId);
            if (targetReservation == null) return;

            _bookings.Remove(targetReservation);
            SaveData();
        }

        public void CancelReservation(int reservationId)
        {
            var targetReservation = _bookings.FirstOrDefault(r => r.Id == reservationId);
            if (targetReservation != null)
            {
                targetReservation.IsCancelled = true;
                SaveData();
            }
        }

        public void DeleteAllReservations()
        {
            _bookings.Clear();
            SaveData();
        }

        public void SaveData()
        {
            var dataPackage = new
            {
                Reservations = _bookings,
                Seats = _seatingArrangement
            };

            var jsonOutput = JsonSerializer.Serialize(dataPackage, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(_jsonPath, jsonOutput);
        }

        public void LoadData()
        {
            if (File.Exists(_jsonPath))
            {
                try
                {
                    var jsonContent = File.ReadAllText(_jsonPath);
                    var deserializedData = JsonSerializer.Deserialize<DataPackage>(jsonContent);

                    if (deserializedData != null)
                    {
                        _bookings = deserializedData.Reservations ?? new List<Reservation>();
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        private class DataPackage
        {
            public List<Reservation> Reservations { get; set; }
            public List<Seat> Seats { get; set; }
        }
    }
}