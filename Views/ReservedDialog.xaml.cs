using System;
using System.Windows;
using Ariketa1.Models;

namespace Ariketa1.Views
{
    public partial class ReservedDialog : Window
    {
        public Reservation Reservation { get; private set; }

        public ReservedDialog(Seat seat, DateTime travelDate)
        {
            InitializeComponent();
            Reservation = new Reservation
            {
                SeatId = seat.Id,
                TravelDate = travelDate,
                ReservationDate = DateTime.Now
            };
            DataContext = Reservation;
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Reservation.PassengerName) ||
                string.IsNullOrWhiteSpace(Reservation.Email))
            {
                MessageBox.Show("Mesedez, bete eremu guztiak.", "Akatsa",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Reservation.TravelDate <= DateTime.Today)
            {
                MessageBox.Show("Bidaiaren data etorkizunekoa izan behar du.", "Akatsa",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            this.DialogResult = true;
            this.Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}