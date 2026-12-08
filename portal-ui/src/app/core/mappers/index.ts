import {
  ClassInfo,
  IAutomationData,
  IAutomationDataSection,
  IAutomationFlow,
  IPriorityStatus,
  ITimeZone,
  IUsers,
  IUserRole,
  IUserStatus,
  LibraryInfo,
  LibraryMethodInfo,
  PagedResult,
} from '@interfaces';

export const UserMapper = {
  fromApiNew(data: any): IUsers {
    return {
      userId: data.userId,
      applicationId: data.applicationId,

      userName: data.userName,
      password: data.password,

      fullName: data.fullName,
      firstName: data.firstName,
      lastName: data.lastName,
      email: data.email,
      phoneNumber: data.phoneNumber,

      roleId: data.roleId,
      roleName: data.roleName,

      isApproved: data.isApproved,
      isLockedOut: data.isLockedOut,
      isSso: data.isSso ?? false,
      priorityId: data.priorityId,
      priorityName: data.priorityName,

      status: data.status,
      statusName: data.statusName,

      timeZoneId: data.timeZoneId,
      timeZoneName: data.timeZoneName,

      teamsProjects: data.teamsProjects,

      twoFactorEnabled: data.twoFactorEnabled,

      lastLoginDate: data.lastLoginDate
        ? new Date(data.lastLoginDate)
        : undefined,

      lastPasswordChangedDate: data.lastPasswordChangedDate
        ? new Date(data.lastPasswordChangedDate)
        : undefined,

      lastLockoutDate: data.lastLockoutDate
        ? new Date(data.lastLockoutDate)
        : undefined,

      failedPasswordAttemptCount: data.failedPasswordAttemptCount,

      resetPasswordToken: data.resetPasswordToken,

      resetPasswordExpiry: data.resetPasswordExpiry
        ? new Date(data.resetPasswordExpiry)
        : undefined,

      photoDocumentId: data.photoDocumentId,
      photoUrl: data.photoUrl,

      comment: data.comment,

      createdBy: data.createdBy,

      createdOn: data.createdOn
        ? new Date(data.createdOn)
        : undefined,

      lastModifiedBy: data.lastModifiedBy,

      lastModifiedOn: data.lastModifiedOn
        ? new Date(data.lastModifiedOn)
        : undefined,

      isDeleted: data.isDeleted,

      roleIds: Array.isArray(data.roleIds)
        ? data.roleIds
        : []

    };
  },
  
  toApiNew(user: IUsers): any {
    return {
      userId: user.userId,
      applicationId: user.applicationId,

      userName: user.userName,
      password: user.password,

      firstName: user.firstName,
      lastName: user.lastName,
      email: user.email,
      phoneNumber: user.phoneNumber,

      roleId: user.roleId,
      roleName: user.roleName,

      isApproved: user.isApproved,
      isLockedOut: user.isLockedOut,
      isSso: user.isSso,
      priorityId: user.priorityId,
      priorityName: user.priorityName,

      status: user.status,
      statusName: user.statusName,

      timeZoneId: user.timeZoneId,
      timeZoneName: user.timeZoneName,

      teamsProjects: user.teamsProjects,

      twoFactorEnabled: user.twoFactorEnabled,

      lastLoginDate: user.lastLoginDate
        ? new Date(user.lastLoginDate)
        : undefined,

      lastPasswordChangedDate: user.lastPasswordChangedDate
        ? new Date(user.lastPasswordChangedDate)
        : undefined,

      lastLockoutDate: user.lastLockoutDate
        ? new Date(user.lastLockoutDate)
        : undefined,

      failedPasswordAttemptCount: user.failedPasswordAttemptCount,

      resetPasswordToken: user.resetPasswordToken,
      resetPasswordExpiry: user.resetPasswordExpiry
        ? new Date(user.resetPasswordExpiry)
        : undefined,

      photoDocumentId: user.photoDocumentId,
      photoUrl: user.photoUrl,

      comment: user.comment,

      createdBy: user.createdBy,
      createdOn: user.createdOn
        ? new Date(user.createdOn)
        : undefined,

      lastModifiedBy: user.lastModifiedBy,
      lastModifiedOn: user.lastModifiedOn
        ? new Date(user.lastModifiedOn)
        : undefined,

      isDeleted: user.isDeleted,
      roleIds: user.roleIds ?? []
    };
  },
  
  emptyNew(): IUsers {
    return {
      userId: '',
      applicationId: undefined,

      userName: '',
      password: '',

      fullName: '',
      firstName: '',
      lastName: '',
      email: '',
      phoneNumber: '',

      roleId: null,
      roleName: '',

      isApproved: true,
      isLockedOut: false,
      isSso: false,
      priorityId: undefined,
      priorityName: '',

      status: undefined,
      statusName: '',

      timeZoneId: undefined,
      timeZoneName: '',

      teamsProjects: '',

      twoFactorEnabled: false,

      lastLoginDate: undefined,
      lastPasswordChangedDate: undefined,
      lastLockoutDate: undefined,

      failedPasswordAttemptCount: 0,

      resetPasswordToken: '',
      resetPasswordExpiry: undefined,

      photoDocumentId: undefined,
      photoUrl: '',

      comment: '',

      createdBy: undefined,
      createdOn: undefined,

      lastModifiedBy: undefined,
      lastModifiedOn: undefined,

      isDeleted: false,
      roleIds: []
    };
  }
};

export const UserRoleMapper = {
  fromApi(data: any): IUserRole {
    return {
      roleId: data.roleId,
      roleName: data.roleName,
    };
  },
};

export const UserStatusMapper = {
  fromApi(data: any): IUserStatus {
    return {
      statusId: data.statusId,
      statusName: data.statusName,
    };
  },
};

export const TimeZoneMapper = {
  fromApi(data: any): ITimeZone {
    return {
      timeZoneId: data.timeZoneId,
      timeZoneName: data.timeZoneName,
      utcOffsetMinutes: data.utcOffsetMinutes,
      description: data.description,
    };
  },
};

export const PriorityStatusMapper = {
  fromApi(data: any): IPriorityStatus {
    return {
      priorityId: data.priorityId,
      priorityName: data.priorityName,
    };
  },
};

export const LibraryMethodInfoMapper = {
  fromApi(data: any): LibraryMethodInfo {
    return {
      methodName: data.methodName,
      testCaseId: data.testCaseId,
      description: data.description,
      priority: data.priority,
    };
  },
};

export const ClassInfoMapper = {
  fromApi(data: any): ClassInfo {
    return {
      className: data.className,
      methods: (data.methods || []).map((m: any) =>
        LibraryMethodInfoMapper.fromApi(m)
      ),
    };
  },
};

export const LibraryInfoMapper = {
  fromApi(data: any): LibraryInfo {
    return {
      libraryName: data.libraryName,
      classes: (data.classes || []).map((c: any) => ClassInfoMapper.fromApi(c)),
    };
  },
};

export const AutomationFlowMapper = {
  fromApi(data: any): IAutomationFlow {
    return {
      flowName: data.flowName,
    };
  },
};

export const AutomationDataSectionMapper = {
  fromApi(data: any): IAutomationDataSection {
    return {
      sectionId: data.sectionId,
      sectionName: data.sectionName,
      flowName: data.flowName,
      isFromModel: !!data.isFromModel,
    };
  },
};

export const AutomationDataMapper = {
  fromApi(data: any): IAutomationData {
    return {
      id: data.id,
      sectionId: data.sectionId,
      sectionName: data.sectionName,
      testContent: data.testContent,
      userId: data.userId,
      environmentId: data.environmentId,
    };
  },
};

export const Mappers = {
  UserMapper: UserMapper,
  UserRoleMapper: UserRoleMapper,
  LibraryInfoMapper: LibraryInfoMapper,
  ClassInfoMapper: ClassInfoMapper,
  LibraryMethodInfoMapper: LibraryMethodInfoMapper,
  AutomationFlowMapper: AutomationFlowMapper,
  AutomationDataSectionMapper: AutomationDataSectionMapper,
  AutomationDataMapper: AutomationDataMapper,
  UserStatusMapper: UserStatusMapper,
  TimeZoneMapper: TimeZoneMapper,
  PriorityStatusMapper: PriorityStatusMapper,
};