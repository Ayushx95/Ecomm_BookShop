// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


// $(document).ready(function () {

//     $("#searchInput").on("keyup", function () {

//         var searchText = $(this).val().toLowerCase();
//         var searchCategory = $("#searchCategory").val();

//         $(".product-card").each(function () {

//             var title = $(this).data("title").toLowerCase();
//             var author = $(this).data("author").toLowerCase();

//             var match = false;

//             if (searchCategory == "all") {
//                 match = title.includes(searchText) || author.includes(searchText);
//             }
//             else if (searchCategory == "title") {
//                 match = title.includes(searchText);
//             }
//             else if (searchCategory == "author") {
//                 match = author.includes(searchText);
//             }

//             if (match) {
//                 $(this).show();
//             }
//             else {
//                 $(this).hide();
//             }

//         });

//     });

// });

// $("#selectAll").on("change", function () {

//     $(".cart-checkbox").prop("checked", $(this).prop("checked"));

// });

// $(".cart-checkbox").on("change", function () {

//     if ($(".cart-checkbox:checked").length == $(".cart-checkbox").length) {
//         $("#selectAll").prop("checked", true);
//     }
//     else {
//         $("#selectAll").prop("checked", false);
//     }

// });