
var dataTable;

$(document).ready(function () {
    loadDataTable();

    $('#combinedSearchInput').on('keyup', function () {
        var searchValue = this.value;
        var searchScope = $('#searchScope').val();

        if (searchScope === "all") {
            dataTable.search(searchValue).draw();
        }
        else {
            dataTable.column(searchScope).search(searchValue).draw();
        }
    });
});

function loadDataTable() {
    dataTable = $('#tblData').DataTable({
        "dom": "t",  // display only the table itself, without its default controls
        "ajax": {
            url: '/Customer/Home/GetAll',
            type: 'GET',
            dataType: 'json'
        },
        "columns": [
            { data: 'title' },
            { data: 'author' },
            { data: 'listPrice' },
            { data: 'soldCount' },
            { data: 'price' }
        ],


        "drawCallback": function () {
            var api = this.api();

            // Get all products and their sold counts
            var allProducts = api.rows().data().toArray();

            var soldCountMap = {};

            allProducts.forEach(function (product) {
                soldCountMap[String(product.id)] = product.soldCount;
            });

            // Update Sold Count on each visible product card
            $('.sold-count').each(function () {
                var productId = String($(this).data('product-id'));

                $(this).text(soldCountMap[productId] ?? 0);
            });

            // Get products matching the current search
            var filteredProducts = api
                .rows({ search: 'applied' })
                .data()
                .toArray();

            var filteredIds = filteredProducts.map(function (product) {
                return String(product.id);
            });

            // Show or hide product cards
            $('.product-card').each(function () {
                var productId = String($(this).data('product-id'));

                $(this).toggle(filteredIds.includes(productId));
            });
        }


    });
}
