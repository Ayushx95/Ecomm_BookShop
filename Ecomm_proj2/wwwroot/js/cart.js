
$(document).ready(function () {

    // Summary button validation
    $('#btnSummary').on('click', function (e) {

        var selectedProducts = $('.product-checkbox:checked').length;

        if (selectedProducts === 0) {
            e.preventDefault();

            swal({
                title: "No Product Selected!",
                text: "Please select at least one product before proceeding.",
                icon: "warning",
                button: "OK"
            });
        }

    });

    // Select All checkbox
    $('#selectAll').on('change', function () {
        $('.product-checkbox').prop('checked', this.checked);
    });

    // Individual product checkboxes
    $('.product-checkbox').on('change', function () {

        var totalCheckboxes = $('.product-checkbox').length;
        var checkedCheckboxes = $('.product-checkbox:checked').length;

        $('#selectAll').prop(
            'checked',
            totalCheckboxes > 0 && totalCheckboxes === checkedCheckboxes
        );
    });

});
