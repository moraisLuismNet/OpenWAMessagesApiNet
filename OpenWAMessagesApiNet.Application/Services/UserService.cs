using AutoMapper;
using OpenWAMessagesApiNet.Application.DTOs.Common;
using OpenWAMessagesApiNet.Application.DTOs.User;
using OpenWAMessagesApiNet.Application.Interfaces;
using OpenWAMessagesApiNet.Domain.Entities;
using OpenWAMessagesApiNet.Domain.Interfaces;

namespace OpenWAMessagesApiNet.Application.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UserService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<UserDto?> GetByEmailAsync(string email)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(email);
        return user is null ? null : _mapper.Map<UserDto>(user);
    }

    public async Task<IEnumerable<UserDto>> GetAllAsync()
    {
        var users = await _unitOfWork.Users.GetAllAsync();
        return _mapper.Map<IEnumerable<UserDto>>(users);
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto)
    {
        var user = _mapper.Map<User>(dto);
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.CompleteAsync();
        return _mapper.Map<UserDto>(user);
    }

    public async Task<UserDto> UpdateAsync(string email, UpdateUserDto dto)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(email)
            ?? throw new KeyNotFoundException($"User with email {email} not found");

        _mapper.Map(dto, user);
        _unitOfWork.Users.Update(user);
        await _unitOfWork.CompleteAsync();
        return _mapper.Map<UserDto>(user);
    }

    public async Task DeleteAsync(string email)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(email)
            ?? throw new KeyNotFoundException($"User with email {email} not found");

        _unitOfWork.Users.Delete(user);
        await _unitOfWork.CompleteAsync();
    }

    public async Task<PagedResultDto<UserDto>> GetPagedAsync(int page, int pageSize)
    {
        var users = await _unitOfWork.Users.GetAllAsync();
        var items = users
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResultDto<UserDto>
        {
            Items = _mapper.Map<IEnumerable<UserDto>>(items),
            TotalCount = users.Count(),
            Page = page,
            PageSize = pageSize
        };
    }
}
