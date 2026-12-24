using System.ComponentModel.DataAnnotations;

namespace OnlineStore.Api.Models.Dto;

public record CategoryDto(int Id, string Name);

public record SaveCategoryRequest([Required, StringLength(50)] string Name);
