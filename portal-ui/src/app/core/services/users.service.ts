import { Injectable } from '@angular/core';
import { HttpService } from './http.service';
import { Observable } from 'rxjs';
import {
  IChangePasswordRequest,
  IPriorityStatus,
  ITimeZone,
  IUsers,
  IUserFilter,
  IUserRole,
  IUserStatus,
} from '@interfaces';
import { Mappers } from '@mappers';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  constructor(private httpService: HttpService) {}

  getAll(): Observable<IUsers[]> {
    return this.httpService.get<IUsers[]>(`Users`, {}, (res: any[]) =>
      res.map(Mappers.UserMapper.fromApiNew)
    );
  }

  getAllNew(): Observable<IUsers[]> {
    return this.httpService.get<IUsers[]>(`Users/new`, {}, (res: any[]) =>
      res.map(Mappers.UserMapper.fromApiNew)
    );
  }

  getFilteredUsers(filters: IUserFilter): Observable<IUsers[]> {
    return this.httpService.post<IUsers[]>('Users/Filters', filters);
  }

  getUserById(userId: number): Observable<IUsers> {
    return this.httpService.get<IUsers>(
      `Users/${userId}`,
      {},
      Mappers.UserMapper.fromApiNew
    );
  }

  getUserByIdNew(userId: string): Observable<IUsers> {
    return this.httpService.get<IUsers>(
      `Users/${userId}`,
      {},
      Mappers.UserMapper.fromApiNew
    );
  }

  uploadPhoto(
    file: File
  ): Observable<{
    documentId: number;
    photoUrl: string;
  }> {

    const formData = new FormData();

    formData.append(
      'file',
      file
    );

    return this.httpService.upload(
      'Users/upload-photo',
      formData
    );
  }

  create(user: IUsers): Observable<any> {
    return this.httpService.post(`Users`, user, Mappers.UserMapper.toApiNew);
  }

  update(user: IUsers): Observable<any> {
    return this.httpService.put(`Users`, user, Mappers.UserMapper.toApiNew);
  }

  getUserRoles(): Observable<IUserRole[]> {
    return this.httpService.get<IUserRole[]>(`Users/roles`, {}, (res: any[]) =>
      res.map(Mappers.UserRoleMapper.fromApi)
    );
  }

  getUserStatuses(): Observable<IUserStatus[]> {
    return this.httpService.get<IUserStatus[]>(
      `Users/status`,
      {},
      (res: any[]) => res.map(Mappers.UserStatusMapper.fromApi)
    );
  }

  getTimeZones(): Observable<ITimeZone[]> {
    return this.httpService.get<ITimeZone[]>(
      `Users/timezones`,
      {},
      (res: any[]) => res.map(Mappers.TimeZoneMapper.fromApi)
    );
  }

  getPriorityStatuses(): Observable<IPriorityStatus[]> {
    return this.httpService.get<IPriorityStatus[]>(
      `Users/priorities`,
      {},
      (res: any[]) => res.map(Mappers.PriorityStatusMapper.fromApi)
    );
  }

  activate(request: any): Observable<any> {
    return this.httpService.post(`Users/activate`, request);
  }

  changePassword(request: IChangePasswordRequest): Observable<any> {
    return this.httpService.post(`Users/change-password`, request);
  }

  updateOwnProfile(formData: FormData): Observable<any> {
    return this.httpService.upload(
      `Users/me/profile`,
      formData
    );
  }

  delete(userId: number): Observable<any> {
    return this.httpService.delete(`Users/${userId}`);
  }

  getUserPhotoNew(userId: string): Observable<Blob> {
    return this.httpService.getBlob(
      `Users/${userId}/photonew`
    );
  }

  getUserPhoto(userId: number): Observable<Blob> {
    return this.httpService.getBlob(
      `Users/${userId}/photo`
    );
  }

  getPhotoByDocumentId(
    documentId: number
  ): Observable<Blob> {

    return this.httpService.getBlob(
      `Users/photo/${documentId}`
    );
  }
}
