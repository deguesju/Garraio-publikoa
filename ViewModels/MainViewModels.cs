using Ariketa1.Models;
using Ariketa1.Services;
using Ariketa1.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Ariketa1.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly IReservationRepository _repository;
        private TransportType _transportSelected;
        private Seat _currentSeat;
        private DateTime _travelDateSelected = DateTime.Today.AddDays(1);
        private Reservation _currentBooking;

        public MainViewModel()
        {
            _repository = new ReservationRepository();
            Seats = new ObservableCollection<SeatViewModel>();
            Reservations = new ObservableCollection<Reservation>();

            RefreshSeats();
            RefreshReservations();

            SelectSeatCommand = new CommandBase<SeatViewModel>(OnSeatSelection);
            CreateReservationCommand = new CommandBase(OnReservationCreate, CanCreateReservation);
            DeleteReservationCommand = new CommandBase(OnReservationDelete, CanDeleteReservation);
        }

        public ObservableCollection<SeatViewModel> Seats { get; }
        public ObservableCollection<Reservation> Reservations { get; }

        public TransportType TransportSelected
        {
            get => _transportSelected;
            set
            {
                _transportSelected = value;
                OnPropertyChanged();
                RefreshSeats();
            }
        }

        public DateTime TravelDateSelected
        {
            get => _travelDateSelected;
            set
            {
                _travelDateSelected = value;
                OnPropertyChanged();
                RefreshSeats(); 
                RefreshReservations();
            }
        }

        public Seat CurrentSeat
        {
            get => _currentSeat;
            set
            {
                _currentSeat = value;
                OnPropertyChanged();
                ((CommandBase)CreateReservationCommand).NotifyCanExecuteChanged();
            }
        }

        public Reservation CurrentBooking
        {
            get => _currentBooking;
            set
            {
                _currentBooking = value;
                OnPropertyChanged();
                ((CommandBase)DeleteReservationCommand).NotifyCanExecuteChanged();
            }
        }

        public ICommand SelectSeatCommand { get; }
        public ICommand CreateReservationCommand { get; }
        public ICommand DeleteReservationCommand { get; }

        public Array TransportOptions => Enum.GetValues(typeof(TransportType));

        private void RefreshSeats()
        {
            Seats.Clear();
            var seatsList = _repository.GetSeats()
                .Where(s => s.TransportType == TransportSelected)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Column);

            foreach (var seat in seatsList)
            {
                bool seatFree = _repository.IsSeatAvailable(seat.Id, TravelDateSelected);

                var seatVm = new SeatViewModel(seat, SelectSeatCommand, seatFree);
                Seats.Add(seatVm);
            }
        }

        private void RefreshReservations()
        {
            Reservations.Clear();
            foreach (var book in _repository.GetActiveReservations())
                Reservations.Add(book);
        }

        private void OnSeatSelection(SeatViewModel seatVm)
        {
            if (!seatVm.IsAvailableForDate)
                return;

            foreach (var seat in Seats)
            {
                seat.IsSelected = false;
            }

            seatVm.IsSelected = true;
            CurrentSeat = seatVm.Seat;
        }

        private bool CanCreateReservation()
        {
            return CurrentSeat != null &&
                   TravelDateSelected > DateTime.Today &&
                   _repository.IsSeatAvailable(CurrentSeat.Id, TravelDateSelected);
        }

        private void OnReservationCreate()
        {
            if (CurrentSeat != null)
            {
                if (!_repository.IsSeatAvailable(CurrentSeat.Id, TravelDateSelected))
                {
                    MessageBox.Show("Eserlekua ez dago erabilgarri hautatutako datarako.",
                                  "Eserlekua Ez Dago Libre",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Warning);
                    RefreshSeats(); 
                    return;
                }

                var dialog = new ReservedDialog(CurrentSeat, TravelDateSelected);
                if (dialog.ShowDialog() == true)
                {
                    var newBooking = dialog.Reservation;
                    newBooking.TransportType = TransportSelected;
                    newBooking.TravelDate = TravelDateSelected; 

                    _repository.AddReservation(newBooking);
                    RefreshSeats(); 
                    RefreshReservations(); 

                    MessageBox.Show($"Erreserba ondo osatu nuen {newBooking.PassengerName}rentzat\n" +
                                  $"Eserlekua: {CurrentSeat.SeatNumber}\n" +
                                  $"Data: {TravelDateSelected:dd/MM/yyyy}",
                                  "Erreserba Egin Da",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);

                    CurrentSeat = null;
                    foreach (var seat in Seats)
                    {
                        seat.IsSelected = false;
                    }
                }
            }
        }

        private bool CanDeleteReservation()
        {
            return CurrentBooking != null;
        }

        private void OnReservationDelete()
        {
            if (CurrentBooking != null)
            {
                var seatNum = GetSeatInfo(CurrentBooking.SeatId);

                var confirmResult = MessageBox.Show(
                    $"Ziur al zaude {CurrentBooking.PassengerName}ren erreserba ezeztatu nahi duzula?\n" +
                    $"Eserlekua: {seatNum}\n" +
                    $"Data: {CurrentBooking.TravelDate:dd/MM/yyyy}",
                    "Berretsi Ezezta",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirmResult == MessageBoxResult.Yes)
                {
                    _repository.CancelReservation(CurrentBooking.Id);
                    RefreshSeats(); 
                    RefreshReservations();

                    MessageBox.Show("Erreserba ondo ezeztatua",
                                  "Ondo Egin Da",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);
                }
            }
        }

        private string GetSeatInfo(int seatId)
        {
            var targetSeat = _repository.GetSeats().FirstOrDefault(s => s.Id == seatId);
            return targetSeat?.SeatNumber ?? seatId.ToString();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class CommandBase : ICommand
    {
        private readonly Action _action;
        private readonly Func<bool> _canExecuteFunc;

        public CommandBase(Action action, Func<bool> canExecuteFunc = null)
        {
            _action = action;
            _canExecuteFunc = canExecuteFunc;
        }

        public bool CanExecute(object parameter) => _canExecuteFunc?.Invoke() ?? true;

        public void Execute(object parameter) => _action();

        public event EventHandler CanExecuteChanged;

        public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    public class CommandBase<TParam> : ICommand
    {
        private readonly Action<TParam> _action;
        private readonly Func<TParam, bool> _canExecuteFunc;

        public CommandBase(Action<TParam> action, Func<TParam, bool> canExecuteFunc = null)
        {
            _action = action;
            _canExecuteFunc = canExecuteFunc;
        }

        public bool CanExecute(object parameter) => _canExecuteFunc?.Invoke((TParam)parameter) ?? true;

        public void Execute(object parameter) => _action((TParam)parameter);

        public event EventHandler CanExecuteChanged;

        public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}