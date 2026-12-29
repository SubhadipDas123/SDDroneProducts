// Create_New_Drone.js
// Handles the "New Drone Form :: Drone Buyout Plans" button toast notifications.




document.getElementById('toastBtn').addEventListener('click', function () {
  // Optional: Configure Toastr options
  toastr.options = {
    "closeButton": true,
    "progressBar": true,
    "positionClass": "toast-top-right",
    "timeOut": "3000"
  };

  // Trigger toast message
  toastr.success('Action completed successfully!', 'Hello!');
});
