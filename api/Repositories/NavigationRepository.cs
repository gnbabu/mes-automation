using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class NavigationRepository : INavigationRepository
    {
        private readonly SqlDataAccessHelper _db;

        public NavigationRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<IEnumerable<NavigationModel>>
            GetByUserGuidAsync(Guid userGuid)
        {
            var parameters =
                new[]
                {
                    new SqlParameter(
                        "@UserId",
                        userGuid)
                };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.NavigationGetByUser,
                parameters,
                MapNavigation);
        }

        private static NavigationModel MapNavigation(
            SqlDataReader reader)
        {
            return new NavigationModel
            {
                NavigationId =
                    reader.GetInt32(
                        reader.GetOrdinal("NavigationID")),

                ParentNavigationId =
                    reader.IsDBNull(
                        reader.GetOrdinal("ParentNavigationID"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal("ParentNavigationID")),

                NavigationCode =
                    reader.GetString(
                        reader.GetOrdinal("NavigationCode")),

                NavigationName =
                    reader.GetString(
                        reader.GetOrdinal("NavigationName")),

                NavigationDescription =
                    reader.GetNullableString(
                        "NavigationDescription") ?? string.Empty,

                Route =
                    reader.GetString(
                        reader.GetOrdinal("Route")),

                Icon =
                    reader.GetNullableString(
                        "Icon") ?? string.Empty,

                DisplayOrder =
                    reader.GetInt32(
                        reader.GetOrdinal("DisplayOrder")),

                CanView =
                    reader.GetBoolean(
                        reader.GetOrdinal("CanView")),

                CanCreate =
                    reader.GetBoolean(
                        reader.GetOrdinal("CanCreate")),

                CanEdit =
                    reader.GetBoolean(
                        reader.GetOrdinal("CanEdit")),

                CanDelete =
                    reader.GetBoolean(
                        reader.GetOrdinal("CanDelete")),

                CanExecute =
                    reader.GetBoolean(
                        reader.GetOrdinal("CanExecute")),

                CanApprove =
                    reader.GetBoolean(
                        reader.GetOrdinal("CanApprove"))
            };
        }
    }
}