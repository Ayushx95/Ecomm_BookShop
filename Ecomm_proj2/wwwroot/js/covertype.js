var dataTable;

$(document).ready(function () {
    loadDataTable();
});

function loadDataTable() {
    dataTable = $('#tblData').DataTable({
        "ajax": {
            "url": "/Admin/CoverType/GetAll"
        },

        "columns": [
            { "data": "name", "width": "70%" },
            {
                "data": "id",
                "render": function (data) {
                    return `
                    <div class="text-center">
                    <a href="/Admin/CoverType/Upsert/${data}"
                    class="btn btn-info">
                    <i class="fas fa-edit"></i>
                    <a/>
                    <a onclick="Delete('/Admin/CoverType/Delete/${data}')"
                    class="btn btn-danger">
                    <i class="fas fa-trash alt"></i>
                    </a>
                    `;
                }
            }
        ]
    })
}

function Delete(url) {
    swal({
        "title": "Want to Delete Data?",
        "text": "Delete Information!!!",
        "icon": "warning",
        "buttons": true,
        "dangerMode": true
    }).then((willDelete) => {
        if (willDelete)
            $.ajax({
                url: url,
                type: "DELETE",
                success: function (data) {
                    if (data.success) {
                        toastr.success(data.message);
                        dataTable.ajax.reload();
                    }
                    else {
                        toastr.error(data.message);
                    }
                }
            })
    })
}